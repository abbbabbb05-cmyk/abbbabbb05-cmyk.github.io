// ECHO SHIFT - Kodla kurulan arayüz (Canvas/EventSystem yok => kurulum hatası yok).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoShift.Game
{
    public static class Ui
    {
        static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.Load<Font>("EchoShift/Font");                 // kendi fontunu koyabilirsin (OFL lisanslı)
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return _font;
            }
        }

        public static TextMesh Label(Transform parent, string text, float height, Color color, int order,
                                     float x = 0f, float y = 0f, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.fontSize = 64;
            tm.characterSize = height * 10f / 64f; // TextMesh: dünya yüksekliği ≈ fontSize * characterSize / 10
            tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.UpperLeft ? TextAlignment.Left
                         : anchor == TextAnchor.MiddleRight || anchor == TextAnchor.UpperRight ? TextAlignment.Right
                         : TextAlignment.Center;
            tm.color = color;
            tm.text = text;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Font.material;
            mr.sortingOrder = order;
            return tm;
        }

        /// <summary>Metni satırlara böler (TextMesh otomatik kaydırmaz).</summary>
        public static string Wrap(string text, int maxChars)
        {
            var words = text.Split(' ');
            var sb = new System.Text.StringBuilder();
            int line = 0;
            foreach (var w in words)
            {
                if (line + w.Length > maxChars && line > 0) { sb.Append('\n'); line = 0; }
                else if (line > 0) { sb.Append(' '); line++; }
                sb.Append(w);
                line += w.Length;
            }
            return sb.ToString();
        }
    }

    /// <summary>Dünya-uzayı buton. App dokunuşları en üstteki aktif butona yönlendirir.</summary>
    public sealed class UiButton : MonoBehaviour
    {
        public static readonly List<UiButton> All = new List<UiButton>();

        public Vector2 Size;
        public int Order;
        public Action OnClick;
        public bool Interactable = true;
        public bool Silent;
        public SpriteRenderer Bg;
        public TextMesh Text;
        public Color BaseColor;
        Vector3 _baseScale;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void OnDestroy() { All.Remove(this); }

        public static UiButton Create(Transform parent, string label, float x, float y, float w, float h,
                                      Color color, int order, Action onClick, float textH = 0.42f, string sprite = "pill")
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            var b = go.AddComponent<UiButton>();
            b.Size = new Vector2(w, h);
            b.Order = order;
            b.OnClick = onClick;
            b.BaseColor = color;
            b._baseScale = Vector3.one;
            if (sprite != null)
            {
                var bgGo = new GameObject("Bg");
                bgGo.transform.SetParent(go.transform, false);
                b.Bg = bgGo.AddComponent<SpriteRenderer>();
                b.Bg.sprite = Gfx.Get(sprite);
                b.Bg.color = color;
                b.Bg.sortingOrder = order;
                var sz = b.Bg.sprite.bounds.size;
                bgGo.transform.localScale = new Vector3(w / sz.x, h / sz.y, 1f);
            }
            if (!string.IsNullOrEmpty(label))
                b.Text = Ui.Label(go.transform, label, textH, Palette.Text, order + 1);
            return b;
        }

        public bool Contains(Vector2 world)
        {
            if (!isActiveAndEnabled) return false;
            Vector2 p = transform.position;
            var s = transform.lossyScale;
            return Mathf.Abs(world.x - p.x) <= Size.x * 0.5f * s.x && Mathf.Abs(world.y - p.y) <= Size.y * 0.5f * s.y;
        }

        public void SetInteractable(bool v)
        {
            Interactable = v;
            if (Bg != null) Bg.color = v ? BaseColor : Color.Lerp(BaseColor, Color.gray, 0.6f) * new Color(1, 1, 1, 0.6f);
            if (Text != null) Text.color = v ? Palette.Text : Palette.TextDim;
        }

        public void SetColor(Color c) { BaseColor = c; if (Bg != null && Interactable) Bg.color = c; }

        public void PressVisual(bool down)
        {
            Tween.Kill(this);
            var from = transform.localScale;
            var to = down ? _baseScale * 0.92f : _baseScale;
            Tween.Run(this, down ? 0.06f : 0.18f, down ? Ease.OutQuad : Ease.OutBack,
                      k => { if (this != null) transform.localScale = Vector3.LerpUnclamped(from, to, k); });
        }

        public static UiButton TopAt(Vector2 world)
        {
            UiButton best = null;
            foreach (var b in All)
            {
                if (b == null || !b.Contains(world)) continue;
                if (best == null || b.Order > best.Order) best = b;
            }
            return best;
        }
    }
}
