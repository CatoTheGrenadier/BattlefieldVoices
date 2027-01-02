using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.MissionViews;

namespace BattlefieldVoices
{
    public sealed class VoiceWheelSlotVM : ViewModel
    {
        private string _displayText = string.Empty;
        private Color _color = Color.White;
        private float _posX;
        private float _posY;
        private float _boxWidth = 220f;
        private float _boxHeight = 56f;
        private int _fontSize = 22;
        private bool _isVisible;
        private bool _isSelected;

        public string IntentId { get; set; } = string.Empty;
        public string RawLabel { get; set; } = string.Empty;

        [DataSourceProperty]
        public string DisplayText
        {
            get => _displayText;
            set { if (_displayText != value) { _displayText = value; OnPropertyChangedWithValue(value, nameof(DisplayText)); } }
        }

        [DataSourceProperty]
        public Color Color
        {
            get => _color;
            set { if (_color != value) { _color = value; OnPropertyChangedWithValue(value, nameof(Color)); } }
        }

        [DataSourceProperty]
        public float PosX
        {
            get => _posX;
            set { if (Math.Abs(_posX - value) > 0.25f) { _posX = value; OnPropertyChangedWithValue(value, nameof(PosX)); } }
        }

        [DataSourceProperty]
        public float PosY
        {
            get => _posY;
            set { if (Math.Abs(_posY - value) > 0.25f) { _posY = value; OnPropertyChangedWithValue(value, nameof(PosY)); } }
        }

        [DataSourceProperty]
        public float BoxWidth
        {
            get => _boxWidth;
            set { if (Math.Abs(_boxWidth - value) > 0.25f) { _boxWidth = value; OnPropertyChangedWithValue(value, nameof(BoxWidth)); } }
        }

        [DataSourceProperty]
        public float BoxHeight
        {
            get => _boxHeight;
            set { if (Math.Abs(_boxHeight - value) > 0.25f) { _boxHeight = value; OnPropertyChangedWithValue(value, nameof(BoxHeight)); } }
        }

        [DataSourceProperty]
        public int FontSize
        {
            get => _fontSize;
            set { if (_fontSize != value) { _fontSize = value; OnPropertyChangedWithValue(value, nameof(FontSize)); } }
        }

        [DataSourceProperty]
        public bool IsVisible
        {
            get => _isVisible;
            set { if (_isVisible != value) { _isVisible = value; OnPropertyChangedWithValue(value, nameof(IsVisible)); } }
        }

        [DataSourceProperty]
        public bool IsSelected
        {
            get => _isSelected;
            set { if (_isSelected != value) { _isSelected = value; OnPropertyChangedWithValue(value, nameof(IsSelected)); } }
        }
    }

    public sealed class VoiceWheelVM : ViewModel
    {
        private bool _isVisible;
        private string _centerText = "Cancel";
        private Color _centerColor = new Color(0.85f, 0.85f, 0.85f, 0.90f);
        private float _centerPosX;
        private float _centerPosY;
        private int _centerFontSize = 24;
        private float _bgSize = 460f;
        private float _bgPosX;
        private float _bgPosY;

        [DataSourceProperty]
        public MBBindingList<VoiceWheelSlotVM> Slots { get; } = new MBBindingList<VoiceWheelSlotVM>();

        [DataSourceProperty]
        public bool IsVisible
        {
            get => _isVisible;
            set { if (_isVisible != value) { _isVisible = value; OnPropertyChangedWithValue(value, nameof(IsVisible)); } }
        }

        [DataSourceProperty]
        public string CenterText
        {
            get => _centerText;
            set { if (_centerText != value) { _centerText = value; OnPropertyChangedWithValue(value, nameof(CenterText)); } }
        }

        [DataSourceProperty]
        public Color CenterColor
        {
            get => _centerColor;
            set { if (_centerColor != value) { _centerColor = value; OnPropertyChangedWithValue(value, nameof(CenterColor)); } }
        }

        [DataSourceProperty]
        public float CenterPosX
        {
            get => _centerPosX;
            set { if (Math.Abs(_centerPosX - value) > 0.25f) { _centerPosX = value; OnPropertyChangedWithValue(value, nameof(CenterPosX)); } }
        }

        [DataSourceProperty]
        public float CenterPosY
        {
            get => _centerPosY;
            set { if (Math.Abs(_centerPosY - value) > 0.25f) { _centerPosY = value; OnPropertyChangedWithValue(value, nameof(CenterPosY)); } }
        }

        [DataSourceProperty]
        public int CenterFontSize
        {
            get => _centerFontSize;
            set { if (_centerFontSize != value) { _centerFontSize = value; OnPropertyChangedWithValue(value, nameof(CenterFontSize)); } }
        }

        [DataSourceProperty]
        public float BgSize
        {
            get => _bgSize;
            set { if (Math.Abs(_bgSize - value) > 0.25f) { _bgSize = value; OnPropertyChangedWithValue(value, nameof(BgSize)); } }
        }

        [DataSourceProperty]
        public float BgPosX
        {
            get => _bgPosX;
            set { if (Math.Abs(_bgPosX - value) > 0.25f) { _bgPosX = value; OnPropertyChangedWithValue(value, nameof(BgPosX)); } }
        }

        [DataSourceProperty]
        public float BgPosY
        {
            get => _bgPosY;
            set { if (Math.Abs(_bgPosY - value) > 0.25f) { _bgPosY = value; OnPropertyChangedWithValue(value, nameof(BgPosY)); } }
        }

        public VoiceWheelVM()
        {
            for (int i = 0; i < 8; i++)
                Slots.Add(new VoiceWheelSlotVM());
        }
    }

    /// <summary>
    /// Hold-V radial voice wheel for both battle and peaceful scenes.
    /// - Short tap V (< 0.22s): keeps existing quick smart random shout / ambient line.
    /// - Hold V (>= 0.22s): opens a clean radial menu with immersive short labels
    ///   (Rally, Charge, Hold, Taunt, Warn, Praise, Rumour, Victory in battle;
    ///    Flirt [tavern w/ maid nearby], Drink, Gossip, Praise, Jest, Loyalty in tavern;
    ///    Greet/Salute, Chat, News, Praise, Local, Loyalty elsewhere).
    /// Supports mouse direction and number keys 1-8.
    /// </summary>
    public sealed class VoiceWheelMissionView : MissionView
    {
        private struct WheelOption
        {
            public string Intent;
            public string Label;
            public WheelOption(string intent, string label) { Intent = intent; Label = label; }
        }

        private const float HoldOpenDelaySec = 0.22f;
        private const float DeadZonePx = 45f;

        private GauntletLayer _layer;
        private VoiceWheelVM _vm;
        private bool _layerAttached;
        private bool _vHeld;
        private bool _wheelOpen;
        private float _vPressTime;
        private int _activeCount;
        private int _selectedIndex = -1;
        private int _lastHoveredSoundIndex = -1;
        private Vec2 _openMousePos;
        private Vec2 _accumDelta;
        private bool _battleMode;
        private int _diagLogs;

        public override void OnMissionScreenInitialize()
        {
            base.OnMissionScreenInitialize();
            try
            {
                _layerAttached = false;
                TryAttachLayer();
            }
            catch (Exception ex)
            {
                HeroVoicePlayer.Log("VoiceWheel init error: " + ex.Message);
            }
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            try
            {
                if (Mission == null || Mission.Mode == MissionMode.Conversation)
                {
                    if (_wheelOpen) CloseWheel(cancel: true);
                    _vHeld = false;
                    return;
                }

                if (!_layerAttached)
                    TryAttachLayer();
                if (_vm == null || _layer == null)
                    return;

                bool ctrlDown = TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.LeftControl) || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.RightControl);
                bool vDown = !ctrlDown && TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.V);
                bool vPressed = !ctrlDown && TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.V);
                float now = Mission.CurrentTime;

                if (vPressed && !_vHeld)
                {
                    _vHeld = true;
                    _vPressTime = now;
                    _wheelOpen = false;
                    _selectedIndex = -1;
                    _accumDelta = Vec2.Zero;
                }

                if (_vHeld && vDown)
                {
                    if (!_wheelOpen && now - _vPressTime >= HoldOpenDelaySec)
                    {
                        OpenWheel();
                    }
                    else if (_wheelOpen)
                    {
                        UpdateWheelSelection();
                    }
                }
                else if (_vHeld && !vDown)
                {
                    _vHeld = false;
                    if (_wheelOpen)
                    {
                        CloseWheel(cancel: false);
                    }
                    else
                    {
                        TriggerQuickTap();
                    }
                }
            }
            catch (Exception ex)
            {
                if (_diagLogs++ < 5)
                    HeroVoicePlayer.Log("VoiceWheel tick error: " + ex.Message);
            }
        }

        private void TryAttachLayer()
        {
            var screen = MissionScreen ?? (TaleWorlds.ScreenSystem.ScreenManager.TopScreen as TaleWorlds.MountAndBlade.View.Screens.MissionScreen);
            if (screen == null)
                return;
            _vm = new VoiceWheelVM();
            _layer = new GauntletLayer("BattlefieldVoicesWheel", 120, false);
            _layer.LoadMovie("BattlefieldVoicesWheel", _vm);
            _layer.InputRestrictions.ResetInputRestrictions();
            screen.AddLayer(_layer);
            _layerAttached = true;
            HeroVoicePlayer.Log("VoiceWheelMissionView layer attached (screen=" + screen.GetType().Name + ")");
        }

        private void OpenWheel()
        {
            if (_vm == null || Agent.Main == null || !Agent.Main.IsActive())
                return;

            var bv = Mission.GetMissionBehavior<BattlefieldVoicesBehavior>();
            var pc = Mission.GetMissionBehavior<PeacefulChatterBehavior>();
            _battleMode = bv != null && bv.IsCombatActive();

            WheelOption[] opts = BuildOptions(pc);
            _activeCount = opts.Length;
            _selectedIndex = -1;
            _accumDelta = Vec2.Zero;
            _openMousePos = TaleWorlds.InputSystem.Input.MousePositionPixel;

            float sw = Screen.RealScreenResolutionWidth;
            float sh = Screen.RealScreenResolutionHeight;
            float uiScale = Math.Max(0.75f, Math.Min(1.6f, sh / 1080f));
            float bgSize = 459f * uiScale;
            float radius = 160f * uiScale;
            float boxW = 112f * uiScale;
            float boxH = 112f * uiScale;
            int fontSz = Math.Max(16, (int)Math.Round(21f * uiScale));

            _vm.BgSize = bgSize;
            _vm.BgPosX = (sw * 0.5f) - (bgSize * 0.5f);
            _vm.BgPosY = (sh * 0.5f) - (bgSize * 0.5f);

            _vm.CenterPosX = (sw * 0.5f) - (95f * uiScale);
            _vm.CenterPosY = (sh * 0.5f) - (32f * uiScale);
            _vm.CenterFontSize = Math.Max(16, (int)Math.Round(20f * uiScale));
            _vm.CenterText = string.Empty;
            _vm.CenterColor = new Color(0.82f, 0.82f, 0.82f, 0.88f);

            for (int i = 0; i < _vm.Slots.Count; i++)
            {
                var slot = _vm.Slots[i];
                if (i >= _activeCount)
                {
                    slot.IsVisible = false;
                    slot.IsSelected = false;
                    continue;
                }
                double angle = -Math.PI * 0.5 + (2.0 * Math.PI * i / _activeCount);
                float cx = (sw * 0.5f) + (float)(Math.Cos(angle) * radius);
                float cy = (sh * 0.5f) + (float)(Math.Sin(angle) * radius);
                slot.IntentId = opts[i].Intent;
                slot.RawLabel = opts[i].Label;
                slot.DisplayText = opts[i].Label;
                slot.BoxWidth = boxW;
                slot.BoxHeight = boxH;
                slot.FontSize = fontSz;
                slot.PosX = cx - boxW * 0.5f;
                slot.PosY = cy - boxH * 0.5f;
                slot.Color = new Color(0.95f, 0.95f, 0.92f, 0.92f);
                slot.IsSelected = false;
                slot.IsVisible = true;
            }

            _vm.IsVisible = true;
            _wheelOpen = true;
            try
            {
                _layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
            }
            catch { }
        }

        private void UpdateWheelSelection()
        {
            if (_vm == null || _activeCount <= 0)
                return;

            // Optional direct number keys 1-8
            InputKey[] numKeys = { InputKey.D1, InputKey.D2, InputKey.D3, InputKey.D4, InputKey.D5, InputKey.D6, InputKey.D7, InputKey.D8 };
            for (int i = 0; i < _activeCount && i < numKeys.Length; i++)
            {
                if (TaleWorlds.InputSystem.Input.IsKeyPressed(numKeys[i]))
                {
                    _selectedIndex = i;
                    ApplyHighlight();
                    return;
                }
            }

            float uiScale = Math.Max(0.75f, Math.Min(1.6f, Screen.RealScreenResolutionHeight / 1080f));
            Vec2 delta = TaleWorlds.InputSystem.Input.MousePositionPixel - _openMousePos;
            if (delta.Length < 4f)
            {
                _accumDelta += new Vec2(TaleWorlds.InputSystem.Input.MouseMoveX, TaleWorlds.InputSystem.Input.MouseMoveY);
                delta = _accumDelta;
            }

            if (delta.Length < DeadZonePx * uiScale)
            {
                _selectedIndex = -1;
            }
            else
            {
                double ang = Math.Atan2(delta.y, delta.x) + Math.PI * 0.5;
                if (ang < 0) ang += Math.PI * 2.0;
                int idx = (int)Math.Floor((ang + Math.PI / _activeCount) / (2.0 * Math.PI / _activeCount)) % _activeCount;
                _selectedIndex = idx;
            }
            ApplyHighlight();
        }

        private void ApplyHighlight()
        {
            float uiScale = Math.Max(0.75f, Math.Min(1.6f, Screen.RealScreenResolutionHeight / 1080f));
            int baseSz = Math.Max(16, (int)Math.Round(21f * uiScale));
            int selSz = Math.Max(18, (int)Math.Round(24f * uiScale));

            for (int i = 0; i < _activeCount; i++)
            {
                var slot = _vm.Slots[i];
                bool sel = (i == _selectedIndex);
                slot.IsSelected = sel;
                slot.Color = sel
                    ? new Color(1.0f, 0.88f, 0.42f, 1.0f)
                    : new Color(0.94f, 0.92f, 0.86f, 0.92f);
                slot.FontSize = sel ? selSz : baseSz;
            }

            if (_selectedIndex != _lastHoveredSoundIndex)
            {
                _lastHoveredSoundIndex = _selectedIndex;
                if (_selectedIndex >= 0)
                {
                    try { SoundEvent.PlaySound2D("event:/ui/default"); } catch { }
                }
            }

            if (_selectedIndex >= 0 && _selectedIndex < _activeCount)
            {
                _vm.CenterText = _vm.Slots[_selectedIndex].RawLabel;
                _vm.CenterColor = new Color(1.0f, 0.84f, 0.30f, 1.0f);
            }
            else
            {
                _vm.CenterText = "Cancel";
                _vm.CenterColor = new Color(0.82f, 0.82f, 0.82f, 0.88f);
            }
        }

        private void CloseWheel(bool cancel)
        {
            _wheelOpen = false;
            if (_vm != null)
                _vm.IsVisible = false;
            try
            {
                _layer?.InputRestrictions.ResetInputRestrictions();
            }
            catch { }

            if (!cancel && _selectedIndex >= 0 && _selectedIndex < _activeCount && _vm != null)
            {
                string intent = _vm.Slots[_selectedIndex].IntentId;
                if (_battleMode)
                    Mission.GetMissionBehavior<BattlefieldVoicesBehavior>()?.TriggerPlayerVoiceByIntent(intent);
                else
                    Mission.GetMissionBehavior<PeacefulChatterBehavior>()?.TriggerPlayerAmbientByIntent(intent);
            }
            _selectedIndex = -1;
        }

        private void TriggerQuickTap()
        {
            var bv = Mission.GetMissionBehavior<BattlefieldVoicesBehavior>();
            if (bv != null && bv.IsCombatActive())
                bv.TriggerPlayerVoiceByIntent("auto");
            else
                Mission.GetMissionBehavior<PeacefulChatterBehavior>()?.TriggerPlayerAmbientByIntent("auto");
        }

        private WheelOption[] BuildOptions(PeacefulChatterBehavior pc)
        {
            if (_battleMode)
            {
                return new[]
                {
                    new WheelOption("rally", "Rally"),
                    new WheelOption("charge", "Charge"),
                    new WheelOption("hold", "Hold"),
                    new WheelOption("taunt", "Taunt"),
                    new WheelOption("warn", "Warn"),
                    new WheelOption("praise", "Praise"),
                    new WheelOption("rumour", "Rumour"),
                    new WheelOption("victory", "Victory"),
                };
            }

            string locId = CampaignMission.Current?.Location?.StringId ?? string.Empty;
            string scene = Mission?.SceneName ?? string.Empty;
            bool isTavern = string.Equals(locId, "tavern", StringComparison.OrdinalIgnoreCase)
                || scene.IndexOf("tavern", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isHall = string.Equals(locId, "lordshall", StringComparison.OrdinalIgnoreCase)
                || scene.IndexOf("hall", StringComparison.OrdinalIgnoreCase) >= 0
                || scene.IndexOf("keep", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isTavern)
            {
                bool hasMaidNearby = pc != null && pc.HasFemaleNpcNearby(Agent.Main, 8.5f);
                return new[]
                {
                    hasMaidNearby ? new WheelOption("flirt", "Flirt") : new WheelOption("greet", "Toast"),
                    new WheelOption("drink", "Drink"),
                    new WheelOption("rumour", "Gossip"),
                    new WheelOption("praise", "Praise"),
                    new WheelOption("regional", "Jest"),
                    new WheelOption("loyalty", "Loyalty"),
                };
            }

            if (isHall)
            {
                return new[]
                {
                    new WheelOption("praise", "Salute"),
                    new WheelOption("greet", "Chat"),
                    new WheelOption("rumour", "News"),
                    new WheelOption("praise", "Praise"),
                    new WheelOption("regional", "Local"),
                    new WheelOption("loyalty", "Loyalty"),
                };
            }

            return new[]
            {
                new WheelOption("greet", "Greet"),
                new WheelOption("drink", "Chat"),
                new WheelOption("rumour", "News"),
                new WheelOption("praise", "Praise"),
                new WheelOption("regional", "Local"),
                new WheelOption("loyalty", "Loyalty"),
            };
        }

        public override void OnMissionScreenFinalize()
        {
            try
            {
                if (_wheelOpen)
                    _layer?.InputRestrictions.ResetInputRestrictions();
                var screen = MissionScreen ?? (TaleWorlds.ScreenSystem.ScreenManager.TopScreen as TaleWorlds.MountAndBlade.View.Screens.MissionScreen);
                if (_layer != null && screen != null)
                    screen.RemoveLayer(_layer);
                _layer = null;
                _vm = null;
                _layerAttached = false;
            }
            catch { }
            base.OnMissionScreenFinalize();
        }
    }
}
