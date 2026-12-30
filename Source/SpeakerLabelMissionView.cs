using System;
using System.Collections.Generic;
using TaleWorlds.Engine;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.MissionViews;

namespace BattlefieldVoices
{
    public sealed class SpeakerLabelItemVM : ViewModel
    {
        private string _displayText = string.Empty;
        private Color _color = Color.White;
        private float _screenPositionX;
        private float _screenPositionY;
        private float _alphaFactor;
        private int _fontSize = 24;
        private float _boxWidth = 520f;
        private float _boxHeight = 68f;
        private bool _isVisible;

        [DataSourceProperty]
        public string DisplayText
        {
            get => _displayText;
            set
            {
                if (_displayText != value)
                {
                    _displayText = value;
                    OnPropertyChangedWithValue(value, nameof(DisplayText));
                }
            }
        }

        [DataSourceProperty]
        public Color Color
        {
            get => _color;
            set
            {
                if (_color != value)
                {
                    _color = value;
                    OnPropertyChangedWithValue(value, nameof(Color));
                }
            }
        }

        [DataSourceProperty]
        public float ScreenPositionX
        {
            get => _screenPositionX;
            set
            {
                if (Math.Abs(_screenPositionX - value) > 0.25f)
                {
                    _screenPositionX = value;
                    OnPropertyChangedWithValue(value, nameof(ScreenPositionX));
                }
            }
        }

        [DataSourceProperty]
        public float ScreenPositionY
        {
            get => _screenPositionY;
            set
            {
                if (Math.Abs(_screenPositionY - value) > 0.25f)
                {
                    _screenPositionY = value;
                    OnPropertyChangedWithValue(value, nameof(ScreenPositionY));
                }
            }
        }

        [DataSourceProperty]
        public float AlphaFactor
        {
            get => _alphaFactor;
            set
            {
                if (Math.Abs(_alphaFactor - value) > 0.01f)
                {
                    _alphaFactor = value;
                    OnPropertyChangedWithValue(value, nameof(AlphaFactor));
                }
            }
        }

        [DataSourceProperty]
        public int FontSize
        {
            get => _fontSize;
            set
            {
                if (_fontSize != value)
                {
                    _fontSize = value;
                    OnPropertyChangedWithValue(value, nameof(FontSize));
                }
            }
        }

        [DataSourceProperty]
        public float BoxWidth
        {
            get => _boxWidth;
            set
            {
                if (Math.Abs(_boxWidth - value) > 0.5f)
                {
                    _boxWidth = value;
                    OnPropertyChangedWithValue(value, nameof(BoxWidth));
                }
            }
        }

        [DataSourceProperty]
        public float BoxHeight
        {
            get => _boxHeight;
            set
            {
                if (Math.Abs(_boxHeight - value) > 0.5f)
                {
                    _boxHeight = value;
                    OnPropertyChangedWithValue(value, nameof(BoxHeight));
                }
            }
        }

        [DataSourceProperty]
        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                if (_isVisible != value)
                {
                    _isVisible = value;
                    OnPropertyChangedWithValue(value, nameof(IsVisible));
                }
            }
        }
    }

    public sealed class SpeakerLabelsVM : ViewModel
    {
        private bool _isEnabled = true;

        [DataSourceProperty]
        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                if (_isEnabled != value)
                {
                    _isEnabled = value;
                    OnPropertyChangedWithValue(value, nameof(IsEnabled));
                }
            }
        }

        [DataSourceProperty]
        public MBBindingList<SpeakerLabelItemVM> Labels { get; }

        public SpeakerLabelsVM()
        {
            Labels = new MBBindingList<SpeakerLabelItemVM>();
            for (int i = 0; i < SpeakerLabelTracker.MaxActiveLabels; i++)
            {
                Labels.Add(new SpeakerLabelItemVM());
            }
        }
    }

    public sealed class SpeakerLabelMissionView : MissionView
    {
        private const float LabelWidth = 520f;
        private const float LabelHeight = 68f;
        private const float FadeOutSec = 0.65f;

        private GauntletLayer _layer;
        private SpeakerLabelsVM _dataSource;
        private bool _layerAttached;
        private int _tickDiagCount;
        private readonly List<SpeakerLabelTracker.Entry> _snapshot = new List<SpeakerLabelTracker.Entry>(SpeakerLabelTracker.MaxActiveLabels);

        private void EnsureLayerAttached()
        {
            if (_layerAttached)
                return;

            var screen = MissionScreen ?? (TaleWorlds.ScreenSystem.ScreenManager.TopScreen as TaleWorlds.MountAndBlade.View.Screens.MissionScreen);
            if (screen == null)
                return;

            if (_dataSource == null)
                _dataSource = new SpeakerLabelsVM();

            if (_layer == null)
            {
                _layer = new GauntletLayer("BattlefieldVoicesSpeakerLabels", 12, false);
                _layer.LoadMovie("BattlefieldVoicesSpeakerLabels", _dataSource);
                _layer.InputRestrictions.ResetInputRestrictions();
            }

            screen.AddLayer(_layer);
            _layerAttached = true;
            HeroVoicePlayer.Log($"SpeakerLabelMissionView layer attached (screen={screen.GetType().Name})");
        }

        public override void OnMissionScreenInitialize()
        {
            base.OnMissionScreenInitialize();
            try
            {
                SpeakerLabelTracker.Clear();
                _layerAttached = false;
                EnsureLayerAttached();
            }
            catch (Exception ex)
            {
                HeroVoicePlayer.Log("SpeakerLabelMissionView init error: " + ex.Message);
            }
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            try
            {
                EnsureLayerAttached();
                var screen = MissionScreen ?? (TaleWorlds.ScreenSystem.ScreenManager.TopScreen as TaleWorlds.MountAndBlade.View.Screens.MissionScreen);
                if (_dataSource == null || Mission == null || screen == null)
                    return;

                Camera camera = screen.CombatCamera;
                if (camera == null)
                {
                    HideAll();
                    return;
                }

                float now = Mission.CurrentTime;
                int count = SpeakerLabelTracker.Snapshot(now, _snapshot);
                float screenW = Screen.RealScreenResolutionWidth;
                float screenH = Screen.RealScreenResolutionHeight;
                int baseFontSize = BattlefieldVoicesSettings.FloatingFontSize;
                int labelRadius = BattlefieldVoicesSettings.FloatingVisibleRadiusMeters;
                float labelRadiusSq = labelRadius * labelRadius;
                Vec3 camPos = camera.Position;

                for (int i = 0; i < _dataSource.Labels.Count; i++)
                {
                    SpeakerLabelItemVM vm = _dataSource.Labels[i];
                    if (i >= count || labelRadius <= 0)
                    {
                        vm.IsVisible = false;
                        continue;
                    }

                    SpeakerLabelTracker.Entry e = _snapshot[i];
                    Vec3 worldPos = (e.Speaker != null && e.Speaker.IsActive())
                        ? e.Speaker.GetEyeGlobalPosition() + new Vec3(0f, 0f, 0.72f)
                        : e.FallbackPos + new Vec3(0f, 0f, 0.72f);

                    float distSq = (worldPos - camPos).LengthSquared;
                    if (distSq > labelRadiusSq)
                    {
                        vm.IsVisible = false;
                        continue;
                    }

                    float dist = (float)Math.Sqrt(distSq);
                    float distScale = Math.Max(0.55f, Math.Min(1.20f, 15.0f / Math.Max(dist, 4.0f)));
                    int fontSize = Math.Max(10, Math.Min(56, (int)Math.Round(baseFontSize * distScale)));
                    float scale = fontSize / 24f;
                    float boxW = LabelWidth * scale;
                    float boxH = LabelHeight * scale;

                    float sx = 0f;
                    float sy = 0f;
                    float w = 0f;
                    MBWindowManager.WorldToScreenInsideUsableArea(camera, worldPos, ref sx, ref sy, ref w);

                    if (w <= 0f || sx < -boxW * 0.5f || sx > screenW + boxW * 0.5f
                        || sy < -boxH || sy > screenH + boxH)
                    {
                        vm.IsVisible = false;
                        if (_tickDiagCount < 10)
                        {
                            _tickDiagCount++;
                            HeroVoicePlayer.Log($"SpeakerLabel culled: '{e.DisplayText}' sx={sx:F0} sy={sy:F0} w={w:F2} res={screenW:F0}x{screenH:F0}");
                        }
                        continue;
                    }

                    float remaining = e.ExpireTime - now;
                    float alpha = remaining < FadeOutSec ? Math.Max(0f, remaining / FadeOutSec) : 1f;

                    vm.DisplayText = e.DisplayText;
                    vm.Color = e.LabelColor;
                    vm.FontSize = fontSize;
                    vm.BoxWidth = boxW;
                    vm.BoxHeight = boxH;
                    vm.ScreenPositionX = sx - (boxW * 0.5f);
                    vm.ScreenPositionY = sy - boxH;
                    vm.AlphaFactor = alpha;
                    vm.IsVisible = true;
                    if (_tickDiagCount < 10)
                    {
                        _tickDiagCount++;
                        HeroVoicePlayer.Log($"SpeakerLabel shown: '{e.DisplayText}' sx={sx:F0} sy={sy:F0} w={w:F2} res={screenW:F0}x{screenH:F0}");
                    }
                }
            }
            catch (Exception ex)
            {
                if (_tickDiagCount < 10)
                {
                    _tickDiagCount++;
                    HeroVoicePlayer.Log("SpeakerLabelMissionView tick error: " + ex.Message);
                }
            }
        }

        private void HideAll()
        {
            if (_dataSource == null)
                return;
            for (int i = 0; i < _dataSource.Labels.Count; i++)
                _dataSource.Labels[i].IsVisible = false;
        }

        public override void OnMissionScreenFinalize()
        {
            try
            {
                SpeakerLabelTracker.Clear();
                var screen = MissionScreen ?? (TaleWorlds.ScreenSystem.ScreenManager.TopScreen as TaleWorlds.MountAndBlade.View.Screens.MissionScreen);
                if (_layer != null && screen != null)
                {
                    screen.RemoveLayer(_layer);
                }
                _layerAttached = false;
                _layer = null;
                _dataSource = null;
            }
            catch (Exception ex)
            {
                if (_tickDiagCount < 10)
                {
                    _tickDiagCount++;
                    HeroVoicePlayer.Log("SpeakerLabelMissionView tick error: " + ex.Message);
                }
            }
            base.OnMissionScreenFinalize();
        }
    }
}
