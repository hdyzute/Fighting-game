using UnityEngine;
using UnityEngine.UIElements;

namespace GamePK.Runtime
{
    internal enum HudAnnouncementKind
    {
        Round,
        Fight,
        KO,
        Win
    }

    internal sealed class MatchHudAnnouncement
    {
        private const float PopUpDuration = 0.12f;
        private const float SettleDuration = 0.16f;
        private const float FadeOutDuration = 0.22f;

        private VisualElement _box;
        private Label _title;
        private Label _subtitle;
        private bool _visible;
        private float _elapsed;
        private float _holdDuration;

        public bool IsVisible => _visible;

        public bool Bind(VisualElement root)
        {
            _box = root.Q<VisualElement>("announcement-box");
            _title = root.Q<Label>("announcement-title");
            _subtitle = root.Q<Label>("announcement-subtitle");
            if (_box != null && !_visible)
            {
                Hide();
            }

            return _box != null;
        }

        public void Show(string title, string subtitle, HudAnnouncementKind kind, float holdDuration)
        {
            if (_box == null || _title == null || _subtitle == null)
            {
                return;
            }

            _visible = true;
            _elapsed = 0f;
            _holdDuration = holdDuration;

            _title.text = title;
            _title.EnableInClassList("announcement-title--fight", kind == HudAnnouncementKind.Fight);
            _title.EnableInClassList("announcement-title--ko", kind == HudAnnouncementKind.KO);
            _title.EnableInClassList("announcement-title--win", kind == HudAnnouncementKind.Win);

            bool hasSubtitle = !string.IsNullOrEmpty(subtitle);
            _subtitle.text = hasSubtitle ? subtitle : string.Empty;
            _subtitle.style.display = hasSubtitle ? DisplayStyle.Flex : DisplayStyle.None;

            _box.style.display = DisplayStyle.Flex;
            _box.style.opacity = 1f;
            _box.style.scale = new Scale(new Vector2(0.55f, 0.55f));
        }

        public void Hide()
        {
            _visible = false;
            _elapsed = 0f;
            _holdDuration = 0f;
            if (_box != null)
            {
                _box.style.display = DisplayStyle.None;
            }
        }

        public void Update(float deltaTime)
        {
            if (!_visible || _box == null)
            {
                return;
            }

            _elapsed += deltaTime;

            float scale;
            float alpha = 1f;
            float introEnd = PopUpDuration + SettleDuration;

            if (_elapsed < PopUpDuration)
            {
                float t = _elapsed / PopUpDuration;
                float eased = 1f - (1f - t) * (1f - t);
                scale = Mathf.Lerp(0.55f, 1.28f, eased);
            }
            else if (_elapsed < introEnd)
            {
                float t = (_elapsed - PopUpDuration) / SettleDuration;
                scale = Mathf.Lerp(1.28f, 1.0f, t);
            }
            else if (_holdDuration > 0f && _elapsed >= introEnd + _holdDuration)
            {
                float fadeElapsed = _elapsed - (introEnd + _holdDuration);
                if (fadeElapsed >= FadeOutDuration)
                {
                    Hide();
                    return;
                }

                float t = fadeElapsed / FadeOutDuration;
                scale = Mathf.Lerp(1.0f, 0.85f, t);
                alpha = 1f - t;
            }
            else
            {
                scale = 1.0f;
            }

            _box.style.scale = new Scale(new Vector2(scale, scale));
            _box.style.opacity = alpha;
        }
    }
}
