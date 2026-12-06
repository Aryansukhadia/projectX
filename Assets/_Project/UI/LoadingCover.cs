using System.Collections;
using ProjectX.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectX.UI
{
    /// <summary>Full-screen cover for scene changes: a fade, a progress bar and a line from the epic.</summary>
    public sealed class LoadingCover
    {
        const int TipCount = 6;

        public readonly VisualElement Root;
        readonly VisualElement fill;
        readonly Label tip;
        int tipIndex;

        public LoadingCover(VisualElement parent)
        {
            Root = Ui.Layer("px-cover", parent);
            // Blocks clicks on whatever is behind while a scene loads.
            Root.pickingMode = PickingMode.Position;
            var column = Ui.El("px-cover-column", Root);
            Ui.Text("Chakravyuha", "px-cover-title", column);
            tip = Ui.Text("", "px-cover-tip", column);
            var bar = Ui.El("px-cover-bar", column);
            fill = Ui.El("px-cover-fill", bar);
            Root.style.opacity = 0f;
            Ui.Show(Root, false);
        }

        public IEnumerator Cover(float seconds)
        {
            tipIndex = (tipIndex + 1) % TipCount;
            Ui.SetText(tip, Loc.T("loading.tip" + (tipIndex + 1)));
            SetProgress(0f);
            Ui.Show(Root, true);
            yield return Fade(Root.resolvedStyle.opacity, 1f, seconds);
        }

        public IEnumerator Reveal(float seconds)
        {
            yield return Fade(1f, 0f, seconds);
            Ui.Show(Root, false);
        }

        public void SetProgress(float progress01) =>
            fill.style.width = Length.Percent(Mathf.Clamp01(progress01) * 100f);

        IEnumerator Fade(float from, float to, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                Root.style.opacity = Mathf.Lerp(from, to, seconds <= 0f ? 1f : Mathf.Clamp01(t / seconds));
                yield return null;
            }
            Root.style.opacity = to;
        }
    }
}
