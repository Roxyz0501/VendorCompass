using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Command;
using Dalamud.Game.Gui.ContextMenu;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Lumina.Excel.Sheets;
using Roxyz0501.Dalamud.CommonUi;

namespace VendorCompass;

public sealed class Plugin : IDalamudPlugin
{
    private readonly IDalamudPluginInterface pi;
    private readonly IContextMenu menu;
    private readonly ICommandManager commands;
    private readonly IGameGui gui;
    private readonly IDataManager data;
    private readonly IClientState client;
    private readonly IObjectTable objects;
    private readonly IAetheryteList destinations;
    private readonly IFramework framework;
    private readonly IPluginLog log;
    private readonly Travel travel;
    private readonly ConfigStore config;
    private readonly LocalizedFonts fonts;
    private readonly StandardPluginInfo dependencyInfo = new(Dependencies.All);
    private readonly CancellationTokenSource cancel = new();
    private readonly Task<Catalog> catalog;
    private readonly CommandInfo command;
    private string language;
    private bool open, focusVendors, catalogErrorReported;
    private string itemName = "";
    private (Vendor Place, string Label)[] rows = [];
    private (Vendor Place, string Label)[] pendingRows = [];
    private readonly Dictionary<(uint Npc, uint Territory), string> labels = new();
    private readonly HashSet<uint> attuned = new();
    private readonly List<(bool Remote, bool Locked, float Distance, uint Npc, int Index)> order = new();
    private Dalamud.Game.ClientLanguage nameLanguage;
    private uint? namedItem;
    private int page;
    private const int PageSize = 12;

    public Plugin(IDalamudPluginInterface pi, IContextMenu menu, ICommandManager commands, IGameGui gui,
        IDataManager data, IClientState client, IObjectTable objects, IAetheryteList destinations,
        ICondition condition, IFramework framework, IPluginLog log)
    {
        this.pi = pi;
        this.menu = menu;
        this.commands = commands;
        this.gui = gui;
        this.data = data;
        this.client = client;
        this.objects = objects;
        this.destinations = destinations;
        this.framework = framework;
        this.log = log;
        Loc.CheckCompleteness();
        config = new(pi.ConfigFile.FullName);
        language = Loc.IsSupported(config.Current.Language) ? config.Current.Language! :
            Loc.FromGame(client.ClientLanguage) ?? Loc.Normalize(pi.UiLanguage) ?? "en";
        config.Change(config.Current with { Language = language });
        travel = new(pi, client, objects, destinations, condition, log);
        fonts = new(pi.UiBuilder.FontAtlas, Loc.Languages.Select(lang => CommandReference.Tab.GetFontText(lang.Code)));
        var game = data.GameData;
        catalog = Task.Run(() => new Catalog(game, cancel.Token));
        command = new((_, _) => Open()) { HelpMessage = T("Vendors") };
        commands.AddHandler(CommandReference.Open, command);
        menu.OnMenuOpened += OnMenu;
        pi.UiBuilder.Draw += Draw;
        pi.UiBuilder.OpenConfigUi += Open;
        pi.UiBuilder.OpenMainUi += Open;
        framework.Update += Update;
        client.Logout += Logout;
        open = config.LoadNotice != null || config.LoadBlocked;
    }

    private string T(string key) => Loc.Get(language, key);
    private void Open() => open = true;
    private void Update(IFramework _)
    {
        travel.Update();
        config.Tick();
        if (catalog.IsFaulted && !catalogErrorReported)
        {
            log.Error(catalog.Exception!, "Could not build vendor index");
            catalogErrorReported = open = true;
        }
    }
    private void Logout(int type, int code)
    {
        travel.End(null);
        config.Flush();
        rows = [];
        pendingRows = [];
        itemName = "";
        namedItem = null;
        labels.Clear();
        attuned.Clear();
        order.Clear();
        open = false;
    }

    private unsafe void OnMenu(IMenuOpenedArgs args)
    {
        if (!config.Current.Enabled || !catalog.IsCompletedSuccessfully) return;
        ulong raw;
        var target = args.Target;
        if (target is MenuTargetInventory inventory)
            raw = inventory.TargetItem?.ItemId ?? 0;
        else if (target is MenuTargetDefault)
        {
            var recipeItem = AgentRecipeItemContext.Instance();
            if (recipeItem != null && args.EventInterfaces.Contains((nint)recipeItem))
                raw = recipeItem->ResultItemId;
            else
                raw = gui.HoveredItem;
            if (raw == 0 && args.AddonName?.StartsWith("ChatLog", StringComparison.Ordinal) == true &&
                AgentChatLog.Instance() is var chat && chat != null && args.EventInterfaces.Contains((nint)chat))
                raw = chat->ContextItemId;
        }
        else return;
        uint id = ItemKey.Normalize(raw);
        if (catalog.Result.Has(id)) AddVendorMenu(args, id);
    }

    private void AddVendorMenu(IMenuOpenedArgs args, uint id)
    {
        args.AddMenuItem(new MenuItem { Name = T("Find"), UseDefaultPrefix = true, OnClicked = _ => ShowVendors(id) });
    }

    private void SortPlaces(IReadOnlyList<Vendor> places)
    {
        var current = client.TerritoryType;
        uint? remote = null;
        int localCount = 0;
        bool checkAttunement = false;
        for (int i = 0; i < places.Count; i++)
        {
            var territory = places[i].Territory;
            if (territory == current) localCount++;
            else if (remote == null) remote = territory;
            else if (remote != territory) checkAttunement = true;
        }

        // Only distinct remote territories can change rank with attunement.
        attuned.Clear();
        if (checkAttunement)
        {
            int count = destinations.Length;
            for (int i = 0; i < count; i++)
                if (destinations[i] is { IsApartment: false, IsSharedHouse: false, SubIndex: 0 } d)
                    attuned.Add(d.TerritoryId);
        }
        var pos = localCount > 1 ? objects.LocalPlayer?.Position ?? Vector3.Zero : Vector3.Zero;
        order.Clear();
        for (int i = 0; i < places.Count; i++)
        {
            var v = places[i];
            bool away = v.Territory != current;
            // The original index preserves stable ordering for equal keys.
            order.Add((away, away && !attuned.Contains(v.Territory),
                away ? v.Territory : Vector3.DistanceSquared(v.Position, pos), v.Npc, i));
        }
        order.Sort();
    }

    private void ShowVendors(uint id)
    {
        var places = catalog.Result.Find(id);
        if (places.Count > 1) SortPlaces(places);
        var gameLanguage = data.Language;
        if (nameLanguage != gameLanguage)
        {
            labels.Clear();
            namedItem = null;
            nameLanguage = gameLanguage;
        }
        var nextName = namedItem == id ? itemName : data.GetExcelSheet<Item>().GetRowOrDefault(id)?.Name.ExtractText();
        Lumina.Excel.ExcelSheet<ENpcResident>? names = null;
        Lumina.Excel.ExcelSheet<TerritoryType>? areas = null;
        // Keep the current page intact until every new row has been resolved.
        if (pendingRows.Length != places.Count) pendingRows = new (Vendor, string)[places.Count];
        for (int i = 0; i < pendingRows.Length; i++)
        {
            var v = places[places.Count == 1 ? 0 : order[i].Index];
            var key = (v.Npc, v.Territory);
            if (!labels.TryGetValue(key, out var label))
            {
                names ??= data.GetExcelSheet<ENpcResident>();
                areas ??= data.GetExcelSheet<TerritoryType>();
                var name = names.GetRowOrDefault(v.Npc)?.Singular.ExtractText();
                var area = areas.GetRowOrDefault(v.Territory)?.PlaceName.ValueNullable?.Name.ExtractText();
                label = $"{(string.IsNullOrWhiteSpace(name) ? $"#{v.Npc}" : name)}  ·  {area}";
                if (name != null && area != null) labels.Add(key, label);
            }
            pendingRows[i] = (v, label);
        }
        itemName = nextName ?? $"#{id}";
        namedItem = nextName == null ? null : id;
        (rows, pendingRows) = (pendingRows, rows);
        page = 0;
        focusVendors = open = true;
        if (travel.Target == null) travel.End(null);
    }

    private void Draw()
    {
        if (!open) return;
        using var font = fonts.Push(language);
        ImGui.SetNextWindowSize(new Vector2(680, 400), ImGuiCond.FirstUseEver);
        if (ImGui.Begin("Vendor Compass###VendorCompass", ref open) && ImGui.BeginTabBar("Tabs"))
        {
            var flags = focusVendors ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
            focusVendors = false;
            if (ImGui.BeginTabItem(T("Vendors") + "###Vendors", flags))
            {
                DrawVendors();
                ImGui.EndTabItem();
            }
            StandardPluginTabs.DrawStandardTrailingTabs(T("Settings"), "Settings", () =>
            {
                var enabled = config.Current.Enabled;
                if (ImGui.Checkbox(T("Menu") + "###Enabled", ref enabled)) config.Change(config.Current with { Enabled = enabled });
                ImGui.TextWrapped(T("SavePolicy"));
                if (config.LoadNotice is { } notice) ImGui.TextWrapped(T(notice));
                if (config.Error != null)
                {
                    ImGui.TextWrapped(T(config.LoadBlocked ? "LoadBlocked" : config.Stopped ? "SaveStopped" : "SaveFailed"));
                    if (!config.LoadBlocked && ImGui.Button(T("RetrySave"))) config.Retry();
                }
            }, T("LanguageSettings"), () =>
            {
                var choice = StandardPluginTabs.DrawLanguageSelector(T("Language"), T("LanguageHelp"), language);
                if (choice == null) return;
                language = choice;
                config.Change(config.Current with { Language = choice });
                command.HelpMessage = T("Vendors");
            }, T("Support"), () => StandardPluginTabs.DrawSupportContent(T("SupportHeading"), T("SupportText"), T("SupportRecipient"), T("OpenKoFi")),
                StandardPluginInfo.Title(language),
                Dependencies.All.Length == 0 ? null : () => dependencyInfo.Draw(pi, language),
                commandsLabel: StandardPluginCommands.Title(language),
                drawCommands: () => CommandReference.Tab.Draw(language));
            ImGui.EndTabBar();
        }
        ImGui.End();
    }

    private void DrawVendors()
    {
        if (travel.Status is { } status) ImGui.TextWrapped(T(status));
        if (travel.Target != null && ImGui.Button(T("Stop"))) travel.End("Stopped");
        if (rows.Length == 0)
        {
            ImGui.TextWrapped(T(catalog.IsFaulted ? "DataError" : catalog.IsCompletedSuccessfully ? "Hint" : "Loading"));
            return;
        }
        // Use the host's game font for game-supplied names.
        var gameFont = pi.UiBuilder.DefaultFontHandle;
        using (gameFont.Push()) ImGui.TextUnformatted(itemName);
        if (rows.Length > PageSize)
        {
            if (ImGui.ArrowButton("##previous", ImGuiDir.Left)) page = Math.Max(0, page - 1);
            ImGui.SameLine();
            ImGui.TextUnformatted($"{page + 1} / {(rows.Length + PageSize - 1) / PageSize}");
            ImGui.SameLine();
            if (ImGui.ArrowButton("##next", ImGuiDir.Right)) page = Math.Min((rows.Length - 1) / PageSize, page + 1);
        }
        var map = T("Map");
        var go = T("Go");
        for (int i = page * PageSize; i < Math.Min((page + 1) * PageSize, rows.Length); i++)
        {
            var (place, label) = rows[i];
            ImGui.PushID(i);
            if (ImGui.SmallButton(map)) gui.OpenMapWithMapLink(place.Territory, place.Map, place.Position);
            ImGui.SameLine();
            ImGui.BeginDisabled(travel.Target != null);
            if (ImGui.SmallButton(go)) travel.Start(place);
            ImGui.EndDisabled();
            ImGui.SameLine();
            using (gameFont.Push()) ImGui.TextUnformatted(label);
            ImGui.PopID();
        }
    }

    public void Dispose()
    {
        menu.OnMenuOpened -= OnMenu;
        framework.Update -= Update;
        client.Logout -= Logout;
        pi.UiBuilder.Draw -= Draw;
        pi.UiBuilder.OpenMainUi -= Open;
        pi.UiBuilder.OpenConfigUi -= Open;
        commands.RemoveHandler(CommandReference.Open);
        travel.End(null);
        cancel.Cancel();
        try { catalog.GetAwaiter().GetResult(); }
        catch (OperationCanceledException) { }
        catch (Exception ex) { log.Warning(ex, "Vendor index unavailable"); }
        cancel.Dispose();
        config.Dispose();
        fonts.Dispose();
    }
}
