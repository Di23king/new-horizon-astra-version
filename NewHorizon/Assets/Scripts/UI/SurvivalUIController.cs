using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using NewHorizon.Core;
using NewHorizon.Crafting;
using NewHorizon.Inventory;
using NewHorizon.Player;
using NewHorizon.Raft;
using NewHorizon.Story;
using NewHorizon.Survival;

namespace NewHorizon.UI
{
    public class SurvivalUIController : MonoBehaviour
    {
        private enum OverlayTab { Crafting, Building, Story }

        private InventorySystem _inventory;
        private HotbarController _hotbar;
        private CraftingSystem _crafting;
        private RaftBuildingSystem _building;
        private PlayerInteractionController _interaction;

        private Canvas _canvas;
        private Font _font;

        // Always-on HUD elements
        private readonly List<Image> _hotbarSlotBgs = new List<Image>();
        private readonly List<Image> _hotbarIconSwatches = new List<Image>();
        private readonly List<Text> _hotbarLabels = new List<Text>();
        private readonly List<Text> _hotbarCounts = new List<Text>();
        private Text _selectedItemBanner;
        private Text _interactPromptText;
        private Text _compassObjectiveText;
        private Text _weatherText;
        private Text _toastText;
        private float _toastTimer;

        // Inventory / Crafting / Building / Story Overlay
        private GameObject _overlayRoot;
        private readonly List<Button> _mainSlotButtons = new List<Button>();
        private readonly List<Image> _mainSlotSwatches = new List<Image>();
        private readonly List<Text> _mainSlotLabels = new List<Text>();
        private readonly List<Text> _mainSlotCounts = new List<Text>();

        private readonly List<Button> _overlayHotbarButtons = new List<Button>();
        private readonly List<Image> _overlayHotbarSwatches = new List<Image>();
        private readonly List<Text> _overlayHotbarLabels = new List<Text>();
        private readonly List<Text> _overlayHotbarCounts = new List<Text>();

        private Text _backpackEquipText;
        private Text _headEquipText;
        private Text _bodyEquipText;

        private Transform _rightContentRoot;
        private OverlayTab _activeTab = OverlayTab.Crafting;

        private bool _hasSelectedSlot;
        private bool _selectedIsHotbar;
        private int _selectedSlotIndex;

        private void Start()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                _inventory = player.GetComponent<InventorySystem>();
                _hotbar = player.GetComponent<HotbarController>();
                _crafting = player.GetComponent<CraftingSystem>();
                _building = player.GetComponent<RaftBuildingSystem>();
                _interaction = player.GetComponent<PlayerInteractionController>();
            }

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureCanvas();
            BuildHudElements();
            BuildOverlay();

            if (_inventory != null) _inventory.OnInventoryChanged += RefreshAllUI;
            if (_hotbar != null) _hotbar.OnSelectionChanged += _ => RefreshHotbar();
            if (StoryManager.Instance != null)
            {
                StoryManager.Instance.OnStoryUpdated += RefreshRightTab;
                StoryManager.Instance.OnStoryNotification += ShowToast;
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPauseChanged += paused =>
                {
                    if (paused && _overlayRoot != null && _overlayRoot.activeSelf)
                    {
                        SetOverlayVisible(false);
                    }
                };
            }

            RefreshAllUI();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.iKey.wasPressedThisFrame)
                {
                    ToggleOverlay(OverlayTab.Crafting);
                }
                else if (Keyboard.current.jKey.wasPressedThisFrame)
                {
                    ToggleOverlay(OverlayTab.Story);
                }
                else if (Keyboard.current.escapeKey.wasPressedThisFrame && _overlayRoot != null && _overlayRoot.activeSelf)
                {
                    SetOverlayVisible(false);
                }
            }

            if (_overlayRoot != null && _overlayRoot.activeSelf && GameManager.Instance != null && !GameManager.Instance.IsOverlayOpen)
            {
                SetOverlayVisible(false);
            }

            if (_interactPromptText != null && _interaction != null)
            {
                _interactPromptText.text = _interaction.CurrentPrompt;
            }

            UpdateCompassAndObjective();
            UpdateWeatherBadge();

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastText != null) _toastText.text = string.Empty;
            }
        }

        private void EnsureCanvas()
        {
            _canvas = GetComponentInParent<Canvas>();
            if (_canvas == null)
            {
                var go = new GameObject("SurvivalExtendedCanvas");
                _canvas = go.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 5;
                var scaler = go.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                go.AddComponent<GraphicRaycaster>();
            }
        }

        private void BuildHudElements()
        {
            // Top-center Compass & Active Story Objective
            var compassBar = MakePanel(_canvas.transform, "CompassBar", new Vector2(680f, 58f), new Color(0.04f, 0.08f, 0.14f, 0.72f));
            var crt = compassBar.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 1f);
            crt.anchorMax = new Vector2(0.5f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = new Vector2(0f, -14f);
            _compassObjectiveText = MakeText(compassBar.transform, "CompassText", "HEADING N · CH I", 14, FontStyle.Bold, Vector2.zero, new Vector2(650f, 48f), new Color(0.92f, 0.96f, 1f), _font);

            // Top-right Weather label
            _weatherText = MakeText(_canvas.transform, "WeatherBadge", "WEATHER: CLEAR", 13, FontStyle.Bold, new Vector2(-24f, -74f), new Vector2(260f, 22f), new Color(0.75f, 0.90f, 0.98f), _font);
            var wrt = _weatherText.rectTransform;
            wrt.anchorMin = Vector2.one;
            wrt.anchorMax = Vector2.one;
            wrt.pivot = Vector2.one;
            _weatherText.alignment = TextAnchor.MiddleRight;

            // Center-bottom Interact prompt & Toast
            _interactPromptText = MakeText(_canvas.transform, "InteractPrompt", "", 17, FontStyle.Bold, new Vector2(0f, -70f), new Vector2(600f, 32f), new Color(1f, 0.95f, 0.72f), _font);
            _toastText = MakeText(_canvas.transform, "StoryToast", "", 19, FontStyle.Bold, new Vector2(0f, 160f), new Vector2(760f, 38f), new Color(0.98f, 0.86f, 0.36f), _font);

            // Bottom-center 9-slot Hotbar
            var hotbarPanel = MakePanel(_canvas.transform, "HotbarPanel", new Vector2(612f, 74f), new Color(0.04f, 0.08f, 0.14f, 0.82f));
            var hrt = hotbarPanel.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0.5f, 0f);
            hrt.anchorMax = new Vector2(0.5f, 0f);
            hrt.pivot = new Vector2(0.5f, 0f);
            hrt.anchoredPosition = new Vector2(0f, 56f);

            _selectedItemBanner = MakeText(hotbarPanel.transform, "SelectedItemName", "", 14, FontStyle.Bold, new Vector2(0f, 52f), new Vector2(360f, 24f), Color.white, _font);

            for (int i = 0; i < InventorySystem.HotbarSlotCount; i++)
            {
                float x = -256f + i * 64f;
                var slotGo = MakePanel(hotbarPanel.transform, $"HotbarSlot_{i}", new Vector2(58f, 58f), new Color(0.10f, 0.16f, 0.24f, 0.95f));
                slotGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, 0f);
                _hotbarSlotBgs.Add(slotGo.GetComponent<Image>());

                var swatch = MakePanel(slotGo.transform, "Swatch", new Vector2(34f, 24f), Color.clear);
                swatch.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 8f);
                _hotbarIconSwatches.Add(swatch.GetComponent<Image>());

                MakeText(slotGo.transform, "KeyNum", $"{i + 1}", 10, FontStyle.Bold, new Vector2(-19f, 20f), new Vector2(18f, 14f), new Color(0.7f, 0.8f, 0.9f), _font);
                _hotbarLabels.Add(MakeText(slotGo.transform, "ItemLbl", "", 9, FontStyle.Normal, new Vector2(0f, -12f), new Vector2(54f, 18f), Color.white, _font));
                var cnt = MakeText(slotGo.transform, "CountLbl", "", 11, FontStyle.Bold, new Vector2(16f, -20f), new Vector2(24f, 16f), new Color(1f, 0.92f, 0.55f), _font);
                _hotbarCounts.Add(cnt);
            }
        }

        private void BuildOverlay()
        {
            _overlayRoot = MakePanel(_canvas.transform, "SurvivalOverlay", new Vector2(1240f, 680f), new Color(0.04f, 0.08f, 0.14f, 0.94f));

            // Header bar
            MakeText(_overlayRoot.transform, "Header", "SURVIVOR PACK  ·  [TAB / I] INVENTORY  ·  [J] JOURNAL  ·  [B] BUILD", 16, FontStyle.Bold, new Vector2(0f, 308f), new Vector2(1160f, 32f), new Color(0.75f, 0.90f, 1f), _font);

            // Left: 30+6 Inventory Grid + 9 Hotbar + 3 Equipment slots
            MakeText(_overlayRoot.transform, "InvTitle", "BACKPACK INVENTORY (30+ SLOTS)", 14, FontStyle.Bold, new Vector2(-290f, 268f), new Vector2(520f, 24f), Color.white, _font);

            int totalMain = InventorySystem.BaseInventorySlots + InventorySystem.MaxBonusSlots; // 36 max
            for (int i = 0; i < totalMain; i++)
            {
                int col = i % 6;
                int row = i / 6;
                float x = -515f + col * 86f;
                float y = 212f - row * 68f;

                int captured = i;
                var btn = MakeSlotButton(_overlayRoot.transform, $"MainSlot_{i}", new Vector2(x, y), new Vector2(78f, 60f), () => OnSlotClicked(false, captured), out Image sw, out Text lbl, out Text cnt);
                _mainSlotButtons.Add(btn);
                _mainSlotSwatches.Add(sw);
                _mainSlotLabels.Add(lbl);
                _mainSlotCounts.Add(cnt);
            }

            // Overlay Hotbar row
            MakeText(_overlayRoot.transform, "HotbarTitle", "HOTBAR (1-9)", 13, FontStyle.Bold, new Vector2(-290f, -210f), new Vector2(520f, 20f), new Color(0.7f, 0.88f, 1f), _font);
            for (int i = 0; i < InventorySystem.HotbarSlotCount; i++)
            {
                float x = -545f + i * 66f;
                int captured = i;
                var btn = MakeSlotButton(_overlayRoot.transform, $"OverlayHB_{i}", new Vector2(x, -252f), new Vector2(60f, 52f), () => OnSlotClicked(true, captured), out Image sw, out Text lbl, out Text cnt);
                _overlayHotbarButtons.Add(btn);
                _overlayHotbarSwatches.Add(sw);
                _overlayHotbarLabels.Add(lbl);
                _overlayHotbarCounts.Add(cnt);
            }

            // Equipment Panel (middle column)
            MakeText(_overlayRoot.transform, "EquipTitle", "EQUIPMENT", 14, FontStyle.Bold, new Vector2(18f, 268f), new Vector2(140f, 24f), Color.white, _font);
            _backpackEquipText = MakeEquipSlot(_overlayRoot.transform, "Backpack", new Vector2(18f, 205f), () => { _inventory?.UnequipToInventory(EquipmentSlotType.Backpack); });
            _headEquipText = MakeEquipSlot(_overlayRoot.transform, "Head", new Vector2(18f, 125f), () => { _inventory?.UnequipToInventory(EquipmentSlotType.Head); });
            _bodyEquipText = MakeEquipSlot(_overlayRoot.transform, "Body", new Vector2(18f, 45f), () => { _inventory?.UnequipToInventory(EquipmentSlotType.Body); });

            MakeActionBtn(_overlayRoot.transform, "UseEquipBtn", "USE / EQUIP", new Vector2(18f, -45f), new Vector2(128f, 38f), () =>
            {
                if (_hasSelectedSlot && _inventory != null)
                {
                    _inventory.UseOrEquipSlot(_selectedIsHotbar, _selectedSlotIndex);
                    _hasSelectedSlot = false;
                    RefreshAllUI();
                }
            });

            // Right Panel Tabs: Crafting | Raft Build | Story Log
            MakeActionBtn(_overlayRoot.transform, "TabCraft", "CRAFTING", new Vector2(215f, 265f), new Vector2(145f, 36f), () => SwitchTab(OverlayTab.Crafting));
            MakeActionBtn(_overlayRoot.transform, "TabBuild", "RAFT BUILD", new Vector2(368f, 265f), new Vector2(145f, 36f), () => SwitchTab(OverlayTab.Building));
            MakeActionBtn(_overlayRoot.transform, "TabStory", "STORY LOG", new Vector2(521f, 265f), new Vector2(145f, 36f), () => SwitchTab(OverlayTab.Story));

            var rightBg = MakePanel(_overlayRoot.transform, "RightContent", new Vector2(465f, 515f), new Color(0.07f, 0.12f, 0.19f, 0.95f));
            rightBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(368f, -20f);
            _rightContentRoot = rightBg.transform;

            _overlayRoot.SetActive(false);
        }

        private void ToggleOverlay(OverlayTab tab)
        {
            if (_overlayRoot == null) return;
            bool opening = !_overlayRoot.activeSelf || _activeTab != tab;
            _activeTab = tab;
            SetOverlayVisible(opening);
            if (opening) RefreshAllUI();
        }

        private void SetOverlayVisible(bool visible)
        {
            if (_overlayRoot != null) _overlayRoot.SetActive(visible);
            _hasSelectedSlot = false;
            GameManager.Instance?.SetOverlayOpen(visible);
        }

        private void SwitchTab(OverlayTab tab)
        {
            _activeTab = tab;
            RefreshRightTab();
        }

        private void OnSlotClicked(bool isHotbar, int index)
        {
            if (_inventory == null) return;

            if (!_hasSelectedSlot)
            {
                InventorySlot clicked = isHotbar ? _inventory.GetHotbarSlot(index) : _inventory.GetMainSlot(index);
                if (clicked.IsEmpty) return;
                _hasSelectedSlot = true;
                _selectedIsHotbar = isHotbar;
                _selectedSlotIndex = index;
                RefreshOverlayGrid();
            }
            else
            {
                if (_selectedIsHotbar == isHotbar && _selectedSlotIndex == index)
                {
                    _inventory.UseOrEquipSlot(isHotbar, index);
                }
                else
                {
                    _inventory.SwapSlots(_selectedIsHotbar, _selectedSlotIndex, isHotbar, index);
                }
                _hasSelectedSlot = false;
                RefreshAllUI();
            }
        }

        private void RefreshAllUI()
        {
            RefreshHotbar();
            if (_overlayRoot != null && _overlayRoot.activeSelf)
            {
                RefreshOverlayGrid();
                RefreshRightTab();
            }
        }

        private void RefreshHotbar()
        {
            if (_inventory == null) return;
            int active = _hotbar != null ? _hotbar.SelectedIndex : 0;

            for (int i = 0; i < InventorySystem.HotbarSlotCount; i++)
            {
                InventorySlot s = _inventory.GetHotbarSlot(i);
                ItemDefinition def = !s.IsEmpty ? ItemDatabase.Instance.GetItem(s.itemId) : null;

                _hotbarSlotBgs[i].color = i == active
                    ? new Color(0.24f, 0.56f, 0.78f, 1f)
                    : new Color(0.10f, 0.16f, 0.24f, 0.95f);
                _hotbarIconSwatches[i].color = def != null ? def.iconColor : Color.clear;
                _hotbarLabels[i].text = def != null ? ShortName(def.displayName) : "";
                _hotbarCounts[i].text = (!s.IsEmpty && s.quantity > 1) ? s.quantity.ToString() : "";
            }

            if (_selectedItemBanner != null)
            {
                ItemDefinition sel = _hotbar != null ? _hotbar.SelectedItem : null;
                _selectedItemBanner.text = sel != null ? sel.displayName : "";
            }
        }

        private void RefreshOverlayGrid()
        {
            if (_inventory == null) return;
            int unlocked = _inventory.ActiveMainSlotCount;

            for (int i = 0; i < _mainSlotButtons.Count; i++)
            {
                bool activeSlot = i < unlocked;
                _mainSlotButtons[i].gameObject.SetActive(activeSlot);
                if (!activeSlot) continue;

                InventorySlot s = _inventory.GetMainSlot(i);
                ItemDefinition def = !s.IsEmpty ? ItemDatabase.Instance.GetItem(s.itemId) : null;
                bool isSel = _hasSelectedSlot && !_selectedIsHotbar && _selectedSlotIndex == i;

                _mainSlotButtons[i].GetComponent<Image>().color = isSel
                    ? new Color(0.86f, 0.68f, 0.22f, 0.95f)
                    : new Color(0.11f, 0.18f, 0.27f, 0.95f);
                _mainSlotSwatches[i].color = def != null ? def.iconColor : Color.clear;
                _mainSlotLabels[i].text = def != null ? ShortName(def.displayName) : "";
                _mainSlotCounts[i].text = (!s.IsEmpty && s.quantity > 1) ? s.quantity.ToString() : "";
            }

            for (int i = 0; i < _overlayHotbarButtons.Count; i++)
            {
                InventorySlot s = _inventory.GetHotbarSlot(i);
                ItemDefinition def = !s.IsEmpty ? ItemDatabase.Instance.GetItem(s.itemId) : null;
                bool isSel = _hasSelectedSlot && _selectedIsHotbar && _selectedSlotIndex == i;

                _overlayHotbarButtons[i].GetComponent<Image>().color = isSel
                    ? new Color(0.86f, 0.68f, 0.22f, 0.95f)
                    : new Color(0.11f, 0.18f, 0.27f, 0.95f);
                _overlayHotbarSwatches[i].color = def != null ? def.iconColor : Color.clear;
                _overlayHotbarLabels[i].text = def != null ? ShortName(def.displayName) : "";
                _overlayHotbarCounts[i].text = (!s.IsEmpty && s.quantity > 1) ? s.quantity.ToString() : "";
            }

            UpdateEquipLabel(_backpackEquipText, "BACKPACK", _inventory.GetEquipmentSlot(EquipmentSlotType.Backpack));
            UpdateEquipLabel(_headEquipText, "HEAD", _inventory.GetEquipmentSlot(EquipmentSlotType.Head));
            UpdateEquipLabel(_bodyEquipText, "BODY", _inventory.GetEquipmentSlot(EquipmentSlotType.Body));
        }

        private void RefreshRightTab()
        {
            if (_rightContentRoot == null) return;
            for (int i = _rightContentRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(_rightContentRoot.GetChild(i).gameObject);
            }

            if (_activeTab == OverlayTab.Crafting) PopulateCraftingTab();
            else if (_activeTab == OverlayTab.Building) PopulateBuildingTab();
            else PopulateStoryTab();
        }

        private void PopulateCraftingTab()
        {
            if (_crafting == null) return;
            int chap = StoryManager.Instance != null ? StoryManager.Instance.CurrentChapter : 1;
            var recipes = _crafting.GetAllRecipes();

            for (int i = 0; i < Mathf.Min(10, recipes.Count); i++)
            {
                var r = recipes[i];
                var outDef = ItemDatabase.Instance.GetItem(r.outputItemId);
                string title = outDef != null ? outDef.displayName : r.outputItemId;
                string reqText = FormatIngredients(r.ingredients);
                bool can = _crafting.CanCraft(r, chap);

                float y = 225f - i * 48f;
                var row = MakePanel(_rightContentRoot, $"RecipeRow_{i}", new Vector2(440f, 42f), can ? new Color(0.12f, 0.25f, 0.34f) : new Color(0.12f, 0.14f, 0.18f));
                row.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, y);

                var lbl = MakeText(row.transform, "Info", $"{title}  ({reqText})", 12, FontStyle.Normal, new Vector2(-58f, 0f), new Vector2(305f, 36f), can ? Color.white : new Color(0.65f, 0.65f, 0.68f), _font);
                lbl.alignment = TextAnchor.MiddleLeft;

                var captured = r;
                var btn = MakeActionBtn(row.transform, "CraftBtn", "CRAFT", new Vector2(158f, 0f), new Vector2(96f, 32f), () =>
                {
                    if (_crafting.Craft(captured, chap))
                    {
                        ShowToast($"Crafted {title}");
                        RefreshAllUI();
                    }
                });
                btn.interactable = can;
            }
        }

        private void PopulateBuildingTab()
        {
            var catalog = BuildableDefinition.DefaultCatalog;
            for (int i = 0; i < Mathf.Min(10, catalog.Count); i++)
            {
                var b = catalog[i];
                string reqText = FormatIngredients(b.cost);
                bool afford = true;
                if (_inventory != null)
                {
                    foreach (var c in b.cost) if (!_inventory.HasItem(c.itemId, c.count)) afford = false;
                }

                float y = 225f - i * 48f;
                var row = MakePanel(_rightContentRoot, $"BuildRow_{i}", new Vector2(440f, 42f), afford ? new Color(0.13f, 0.26f, 0.28f) : new Color(0.12f, 0.14f, 0.18f));
                row.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, y);

                var lbl = MakeText(row.transform, "Info", $"{b.displayName}  ({reqText})", 12, FontStyle.Normal, new Vector2(-58f, 0f), new Vector2(305f, 36f), Color.white, _font);
                lbl.alignment = TextAnchor.MiddleLeft;

                var captured = b;
                MakeActionBtn(row.transform, "SelectBuildBtn", "PLACE", new Vector2(158f, 0f), new Vector2(96f, 32f), () =>
                {
                    _building?.SelectBuildable(captured);
                    SetOverlayVisible(false);
                });
            }
        }

        private void PopulateStoryTab()
        {
            var sm = StoryManager.Instance;
            if (sm == null) return;

            var chap = sm.ActiveChapterData;
            string header = chap != null ? $"{chap.chapterTitle}\n{chap.objectiveSummary}" : "Explore the ocean.";
            var objText = MakeText(_rightContentRoot, "ObjectiveBox", header, 13, FontStyle.Bold, new Vector2(0f, 210f), new Vector2(435f, 68f), new Color(1f, 0.90f, 0.50f), _font);
            objText.alignment = TextAnchor.UpperLeft;

            float y = 135f;
            foreach (var tx in sm.AllTransmissions)
            {
                if (!sm.DecodedTransmissionIds.Contains(tx.transmissionId)) continue;
                var txt = MakeText(_rightContentRoot, $"Tx_{tx.transmissionId}", $"[RADIO {tx.frequencyLabel}] {tx.sender}: {tx.transcript}", 11, FontStyle.Italic, new Vector2(0f, y), new Vector2(435f, 58f), new Color(0.65f, 0.92f, 1f), _font);
                txt.alignment = TextAnchor.UpperLeft;
                y -= 64f;
            }

            foreach (var j in sm.AllJournals)
            {
                if (!sm.DiscoveredJournalIds.Contains(j.journalId)) continue;
                var txt = MakeText(_rightContentRoot, $"J_{j.journalId}", $"[JOURNAL: {j.title} — {j.author}]\n{j.body}", 11, FontStyle.Normal, new Vector2(0f, y), new Vector2(435f, 84f), Color.white, _font);
                txt.alignment = TextAnchor.UpperLeft;
                y -= 90f;
            }
        }

        private void UpdateCompassAndObjective()
        {
            if (_compassObjectiveText == null || Camera.main == null) return;

            float yaw = Camera.main.transform.eulerAngles.y;
            string cardinal = yaw < 45f || yaw >= 315f ? "N" : (yaw < 135f ? "E" : (yaw < 225f ? "S" : "W"));

            var sm = StoryManager.Instance;
            var chap = sm != null ? sm.ActiveChapterData : null;
            if (chap != null)
            {
                Vector3 toTarget = chap.targetWorldPosition - Camera.main.transform.position;
                toTarget.y = 0f;
                int dist = Mathf.RoundToInt(toTarget.magnitude);
                string bearing = GetBearingLabel(toTarget);
                _compassObjectiveText.text = $"FACING {cardinal} ({Mathf.RoundToInt(yaw)}°)  ·  {chap.chapterTitle.ToUpperInvariant()}  ·  {chap.targetIslandName} ({dist}m {bearing})";
            }
            else
            {
                _compassObjectiveText.text = $"FACING {cardinal} ({Mathf.RoundToInt(yaw)}°)";
            }
        }

        private void UpdateWeatherBadge()
        {
            if (_weatherText == null || WeatherSystem.Instance == null) return;
            _weatherText.text = $"WEATHER: {WeatherSystem.Instance.CurrentWeather.ToString().ToUpperInvariant()}";
        }

        private void ShowToast(string message)
        {
            if (_toastText == null) return;
            _toastText.text = message;
            _toastTimer = 5f;
        }

        private string FormatIngredients(List<RecipeIngredient> list)
        {
            var parts = new List<string>();
            foreach (var ing in list)
            {
                var def = ItemDatabase.Instance.GetItem(ing.itemId);
                string n = def != null ? ShortName(def.displayName) : ing.itemId;
                int have = _inventory != null ? _inventory.GetItemCount(ing.itemId) : 0;
                parts.Add($"{n} {have}/{ing.count}");
            }
            return string.Join(", ", parts);
        }

        private static string GetBearingLabel(Vector3 dir)
        {
            if (dir.sqrMagnitude < 1f) return "HERE";
            float angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            return dirs[Mathf.RoundToInt(angle / 45f) % 8];
        }

        private static void UpdateEquipLabel(Text label, string prefix, InventorySlot slot)
        {
            if (label == null) return;
            if (slot.IsEmpty) label.text = $"{prefix}\n(Empty)";
            else
            {
                var def = ItemDatabase.Instance.GetItem(slot.itemId);
                label.text = $"{prefix}\n{(def != null ? def.displayName : slot.itemId)}";
            }
        }

        private static string ShortName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            return name.Length <= 10 ? name : name.Substring(0, 9) + ".";
        }

        private static GameObject MakePanel(Transform parent, string name, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.rectTransform.sizeDelta = size;
            return go;
        }

        private static Text MakeText(Transform parent, string name, string text, int size, FontStyle style, Vector2 pos, Vector2 box, Color color, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.text = text;
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.rectTransform.anchoredPosition = pos;
            txt.rectTransform.sizeDelta = box;
            return txt;
        }

        private Button MakeSlotButton(Transform parent, string name, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, out Image swatch, out Text label, out Text count)
        {
            var go = MakePanel(parent, name, size, new Color(0.11f, 0.18f, 0.27f, 0.95f));
            go.GetComponent<RectTransform>().anchoredPosition = pos;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            var swGo = MakePanel(go.transform, "Swatch", new Vector2(size.x * 0.52f, size.y * 0.36f), Color.clear);
            swGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 9f);
            swatch = swGo.GetComponent<Image>();

            label = MakeText(go.transform, "Lbl", "", 9, FontStyle.Normal, new Vector2(0f, -12f), new Vector2(size.x - 4f, 18f), Color.white, _font);
            count = MakeText(go.transform, "Cnt", "", 11, FontStyle.Bold, new Vector2(size.x * 0.28f, -size.y * 0.28f), new Vector2(26f, 16f), new Color(1f, 0.92f, 0.55f), _font);
            return btn;
        }

        private Text MakeEquipSlot(Transform parent, string title, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var go = MakePanel(parent, $"Equip_{title}", new Vector2(128f, 66f), new Color(0.11f, 0.18f, 0.27f, 0.95f));
            go.GetComponent<RectTransform>().anchoredPosition = pos;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            return MakeText(go.transform, "Label", title, 11, FontStyle.Bold, Vector2.zero, new Vector2(118f, 56f), Color.white, _font);
        }

        private Button MakeActionBtn(Transform parent, string name, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var go = MakePanel(parent, name, size, new Color(0.16f, 0.38f, 0.54f, 1f));
            go.GetComponent<RectTransform>().anchoredPosition = pos;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            MakeText(go.transform, "Label", label, 13, FontStyle.Bold, Vector2.zero, size, Color.white, _font);
            return btn;
        }
    }
}
