using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>
    /// Text in the hand of the title: each letter is a few chalk strokes, a little different every time. It can be
    /// written out stroke by stroke.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Lettering : MaskableGraphic
    {
        const float LineHeight = 1.75f;
        const float Gap = 0.24f;

        string text = "";
        float size = 30f;
        float weight = 0.13f;
        float written = 1f;
        TextAnchor anchor = TextAnchor.MiddleCenter;

        readonly List<List<Vector2>> strokes = new();
        bool isStale = true;
        float length;

        public string Text
        {
            get => text;
            set
            {
                value = (value ?? "").ToUpperInvariant();
                if (text == value) return;
                text = value;
                isStale = true;
                SetVerticesDirty();
            }
        }

        /// <summary>Height of a capital letter.</summary>
        public float Size
        {
            get => size;
            set { size = value; isStale = true; SetVerticesDirty(); }
        }

        /// <summary>Thickness of the chalk, as a part of the size.</summary>
        public float Weight
        {
            get => weight;
            set { weight = value; SetVerticesDirty(); }
        }

        public TextAnchor Anchor
        {
            get => anchor;
            set { anchor = value; isStale = true; SetVerticesDirty(); }
        }

        /// <summary>How much of it has been written, from 0 to 1.</summary>
        public float Written
        {
            get => written;
            set
            {
                if (Mathf.Approximately(written, value)) return;
                written = value;
                SetVerticesDirty();
            }
        }

        public static Lettering Create(Transform parent, string text, float size, Color colour, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var made = new GameObject("Text " + text, typeof(RectTransform)).AddComponent<Lettering>();
            made.transform.SetParent(parent, false);
            made.raycastTarget = false;
            made.color = colour;
            made.size = size;
            made.anchor = anchor;
            made.Text = text;
            return made;
        }

        public float MeasureWidth()
        {
            float widest = 0f;
            foreach (string line in text.Split('\n')) widest = Mathf.Max(widest, MeasureLine(line));
            return widest * size;
        }

        /// <summary>The text with a new line wherever it would get wider than this.</summary>
        public string Wrap(string words, float width)
        {
            string wrapped = "", line = "";
            foreach (string word in words.ToUpperInvariant().Split(' '))
            {
                string longer = line == "" ? word : line + " " + word;
                if (line != "" && MeasureLine(longer) * size > width)
                {
                    wrapped += line + "\n";
                    longer = word;
                }
                line = longer;
            }
            return wrapped + line;
        }

        static float MeasureLine(string line)
        {
            float width = 0f;
            foreach (char letter in line) width += Letters.Get(letter).Width + Gap;
            return Mathf.Max(0f, width - Gap);
        }

        void LayOut()
        {
            isStale = false;
            strokes.Clear();
            length = 0f;
            string[] lines = text.Split('\n');
            float height = (1f + (lines.Length - 1) * LineHeight) * size;
            int column = (int)anchor % 3, row = (int)anchor / 3;
            Rect area = rectTransform.rect;
            float top = row == 0 ? area.yMax : row == 1 ? area.center.y + height * 0.5f : area.yMin + height;
            var random = new System.Random(text.Length * 31 + 7);
            float Jitter(float amount) => ((float)random.NextDouble() - 0.5f) * amount;

            for (int i = 0; i < lines.Length; i++)
            {
                float width = MeasureLine(lines[i]) * size;
                float x = column == 0 ? area.xMin : column == 1 ? area.center.x - width * 0.5f : area.xMax - width;
                float y = top - size - i * LineHeight * size;
                foreach (char symbol in lines[i])
                {
                    Letters.Letter letter = Letters.Get(symbol);
                    float lean = Jitter(0.09f), lift = Jitter(0.07f) * size, stretch = 1f + Jitter(0.07f);
                    foreach (Vector2[] drawn in letter.Strokes)
                    {
                        var stroke = new List<Vector2>(drawn.Length);
                        foreach (Vector2 point in drawn)
                            stroke.Add(new Vector2(x + (point.x + point.y * lean) * size, y + lift + point.y * stretch * size));
                        for (int p = 1; p < stroke.Count; p++) length += Vector2.Distance(stroke[p - 1], stroke[p]);
                        strokes.Add(stroke);
                    }
                    x += (letter.Width + Gap) * size;
                }
            }
        }

        protected override void OnRectTransformDimensionsChange()
        {
            isStale = true;
            base.OnRectTransformDimensionsChange();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (isStale) LayOut();
            float left = written >= 1f ? float.MaxValue : length * written;
            foreach (List<Vector2> stroke in strokes)
            {
                if (left <= 0f) break;
                left -= DrawStroke(mesh, stroke, left);
            }
        }

        float DrawStroke(VertexHelper mesh, List<Vector2> stroke, float left)
        {
            float half = size * weight * 0.5f;
            float drawn = 0f;
            Vector2 lastSide = Vector2.zero;
            for (int i = 0; i < stroke.Count; i++)
            {
                Vector2 point = stroke[i];
                if (i > 0)
                {
                    float step = Vector2.Distance(stroke[i - 1], point);
                    if (drawn + step > left)
                    {
                        point = Vector2.Lerp(stroke[i - 1], point, (left - drawn) / Mathf.Max(step, 0.001f));
                        step = left - drawn;
                        Join(mesh, point, lastSide, half);
                        return drawn + step + 0.001f;
                    }
                    drawn += step;
                }
                Vector2 before = i > 0 ? (point - stroke[i - 1]).normalized : Vector2.zero;
                Vector2 after = i < stroke.Count - 1 ? (stroke[i + 1] - point).normalized : Vector2.zero;
                Vector2 along = before + after;
                along = along.sqrMagnitude < 0.01f ? before : along.normalized;
                var side = new Vector2(-along.y, along.x);
                float mitre = i > 0 && i < stroke.Count - 1 ? 1f / Mathf.Max(0.55f, Vector2.Dot(along, after)) : 1f;
                lastSide = side * mitre;
                if (i == 0) Cap(mesh, point, half);
                if (i == 0) BeginLine(mesh, point, lastSide, half);
                else Join(mesh, point, lastSide, half);
                if (i == stroke.Count - 1) Cap(mesh, point, half);
            }
            return drawn;
        }

        void BeginLine(VertexHelper mesh, Vector2 point, Vector2 side, float half)
        {
            mesh.AddVert(point + side * half, color, Vector2.zero);
            mesh.AddVert(point - side * half, color, Vector2.zero);
        }

        void Join(VertexHelper mesh, Vector2 point, Vector2 side, float half)
        {
            BeginLine(mesh, point, side, half);
            int n = mesh.currentVertCount;
            mesh.AddTriangle(n - 4, n - 2, n - 3);
            mesh.AddTriangle(n - 3, n - 2, n - 1);
        }

        void Cap(VertexHelper mesh, Vector2 point, float half)
        {
            const int Sides = 8;
            int first = mesh.currentVertCount;
            for (int i = 0; i < Sides; i++)
            {
                float angle = i * 2f * Mathf.PI / Sides;
                mesh.AddVert(point + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * half, color, Vector2.zero);
                if (i > 1) mesh.AddTriangle(first, first + i - 1, first + i);
            }
        }
    }
}
