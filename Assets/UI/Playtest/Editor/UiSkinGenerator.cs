using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CatFishSlap.Phase5.Editor
{
    // Draws the CatFishSlap UI skin procedurally: chunky sticker-style shapes with a thick dark
    // outline, candy colours and a glossy highlight, matching the logo and card art.
    // Output: Assets/Art/UI/V2/*.png (same names, sizes and 9-slice borders as before) and a
    // preview sheet at Tools/art/preview_ui_v3.png. Run: CatFishSlap > Playtest > Generate UI Skin.
    public static class UiSkinGenerator
    {
        private static readonly Color Ink = Hex("#1b1230");
        private static readonly Color BlueTop = Hex("#38b6f7"), BlueBot = Hex("#1c7fd6"), Navy = Hex("#14498f");
        private static readonly Color Yellow = Hex("#ffd23f"), Orange = Hex("#ff8a1f"), DeepOrange = Hex("#e8590c");
        private static readonly Color Mint = Hex("#3ddc97"), MintDeep = Hex("#1fa86a");
        private static readonly Color Red = Hex("#ff4f5e"), RedDeep = Hex("#d62839");
        // Deep per-colour outlines (Clash of Clans style) instead of one black ink.
        private static readonly Color BlueLine = Hex("#0d3a8c"), OrangeLine = Hex("#8f3300"), GreenLine = Hex("#0a5c3b"),
            RedLine = Hex("#80101f"), GoldLine = Hex("#8a4a00");
        private static readonly Color Cream = Hex("#fff6dc"), Peach = Hex("#f7d39a"), Lilac = Hex("#8a82a8");

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out var color);
            return color;
        }

        // ---- canvas ---------------------------------------------------------------------------

        private sealed class Art
        {
            public readonly int W, H;
            public readonly Color[] Px; // top-left origin

            public Art(int w, int h)
            {
                W = w; H = h; Px = new Color[w * h];
            }

            public void Fill(Func<float, float, float> sdf, Func<float, float, Color> color)
            {
                for (var y = 0; y < H; y++)
                for (var x = 0; x < W; x++)
                {
                    var coverage = Mathf.Clamp01(0.5f - sdf(x + 0.5f, y + 0.5f));
                    if (coverage <= 0f) continue;
                    var src = color(x + 0.5f, y + 0.5f);
                    var a = coverage * src.a;
                    var dst = Px[y * W + x];
                    var outA = a + dst.a * (1 - a);
                    if (outA <= 0f) continue;
                    var rgb = ((Vector3)(Vector4)src * a + (Vector3)(Vector4)dst * dst.a * (1 - a)) / outA;
                    Px[y * W + x] = new Color(rgb.x, rgb.y, rgb.z, outA);
                }
            }

            public void Fill(Func<float, float, float> sdf, Color flat) => Fill(sdf, (x, y) => flat);

            // Removes coverage where the sdf says "inside" (used to cut notches and windows).
            public void Erase(Func<float, float, float> sdf)
            {
                for (var y = 0; y < H; y++)
                for (var x = 0; x < W; x++)
                {
                    var cut = Mathf.Clamp01(0.5f - sdf(x + 0.5f, y + 0.5f));
                    if (cut <= 0f) continue;
                    var p = Px[y * W + x];
                    p.a *= 1 - cut;
                    Px[y * W + x] = p;
                }
            }

            public Texture2D ToTexture()
            {
                var texture = new Texture2D(W, H, TextureFormat.RGBA32, false);
                var flipped = new Color[W * H];
                for (var y = 0; y < H; y++)
                    Array.Copy(Px, y * W, flipped, (H - 1 - y) * W, W);
                texture.SetPixels(flipped);
                texture.Apply(false, false);
                return texture;
            }
        }

        // ---- signed distance helpers ----------------------------------------------------------

        private static float RR(float x, float y, float cx, float cy, float hw, float hh, float r)
        {
            var qx = Mathf.Abs(x - cx) - (hw - r);
            var qy = Mathf.Abs(y - cy) - (hh - r);
            return Mathf.Sqrt(Mathf.Pow(Mathf.Max(qx, 0), 2) + Mathf.Pow(Mathf.Max(qy, 0), 2)) +
                Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        private static float Circle(float x, float y, float cx, float cy, float r) =>
            Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        private static float Triangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
            Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
            var pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            var pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            var pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            var s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            var d = Vector2.Min(Vector2.Min(
                new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        // Inigo Quilez heart; the tip is at the origin, y grows upward.
        private static float Heart(float px, float py)
        {
            px = Mathf.Abs(px);
            if (py + px > 1f)
                return Mathf.Sqrt((px - 0.25f) * (px - 0.25f) + (py - 0.75f) * (py - 0.75f)) - Mathf.Sqrt(2f) / 4f;
            var a = px * px + (py - 1f) * (py - 1f);
            var m = 0.5f * Mathf.Max(px + py, 0f);
            var b = (px - m) * (px - m) + (py - m) * (py - m);
            return Mathf.Sqrt(Mathf.Min(a, b)) * Mathf.Sign(px - py);
        }

        // ---- reusable pieces ------------------------------------------------------------------

        private static void Paw(Art art, float cx, float cy, float s, Color color)
        {
            var toes = new[] { new Vector2(-0.62f, -0.18f), new Vector2(-0.22f, -0.62f),
                new Vector2(0.22f, -0.62f), new Vector2(0.62f, -0.18f) };
            foreach (var toe in toes)
                art.Fill((x, y) => Circle(x, y, cx + toe.x * s, cy + toe.y * s, 0.21f * s), color);
            art.Fill((x, y) => (Mathf.Sqrt((x - cx) * (x - cx) + ((y - (cy + 0.34f * s)) / 0.82f) *
                ((y - (cy + 0.34f * s)) / 0.82f)) - 0.52f * s) * 0.82f, color);
        }

        // Rounded panel with real depth: a darker slab under the body (Clash of Clans), a deep colour
        // outline, a thick white frame (Paper.io), a bevelled gradient interior with a dotted paper grain
        // and a glossy highlight. Bands use fixed pixel heights so they stay inside the 9-slice borders.
        private const float Depth = 12f;

        private static Art Panel(int w, int h, float radius, float t, Color top, Color bottom,
            float lip, float header = 0f, Color? headerColor = null, float glossHeight = 14f,
            float glossAlpha = 0.40f, Color? lineColor = null)
        {
            var line = lineColor ?? BlueLine;
            var hb = h - Depth;
            var lineT = Mathf.Round(t * 0.34f);
            var art = new Art(w, h);
            Func<float, float, float> outer = (x, y) => RR(x, y, w / 2f, hb / 2f, w / 2f - 0.5f, hb / 2f - 0.5f, radius);
            Func<float, float, float> slab = (x, y) => RR(x, y, w / 2f, hb / 2f + Depth, w / 2f - 0.5f, hb / 2f - 0.5f, radius);
            art.Fill(slab, Color.Lerp(line, Color.black, 0.4f));
            art.Fill(outer, line);
            art.Fill((x, y) => outer(x, y) + lineT, (x, y) => y > hb * 0.55f ? Hex("#cfdcee") : Color.white);
            Func<float, float, float> inner = (x, y) => outer(x, y) + t;
            art.Fill(inner, (x, y) =>
            {
                if (header > 0f && y < t + header) return headerColor ?? Yellow;
                Color c;
                if (y > hb - t - lip) c = Color.Lerp(bottom, line, 0.32f);
                else c = Color.Lerp(top, bottom, Mathf.Clamp01((y - t) / (hb - 2f * t)) * 0.8f);
                // Dotted paper grain.
                var gx = (x % 26f) - 13f; var gy = ((y + (Mathf.Floor(x / 26f) % 2f) * 13f) % 26f) - 13f;
                if (gx * gx + gy * gy < 7f) c = Color.Lerp(c, Color.white, 0.10f);
                return c;
            });
            if (header > 0f)
                art.Fill((x, y) => Mathf.Max(inner(x, y), Mathf.Abs(y - (t + header + 2f)) - 2.5f), GoldLine);
            art.Fill((x, y) => Mathf.Max(outer(x, y) + lineT + 0.5f, -(inner(x, y) + 0.5f)), Color.Lerp(line, Color.white, 0.35f));
            var gyy = t + (header > 0f ? 9f : 11f);
            art.Fill((x, y) => Mathf.Max(inner(x, y) + 2f,
                    RR(x, y, w * 0.40f, gyy + glossHeight / 2f, Mathf.Max(radius, w * 0.30f), glossHeight / 2f, glossHeight / 2f)),
                new Color(1, 1, 1, glossAlpha));
            return art;
        }

        // Chunky candy button on a darker slab: deep outline, bright top, thick lip, white rim, gloss bar.
        private static Art Button(int w, int h, Color top, Color bottom, Color lipColor, Color line)
        {
            const float t = 13f;
            var hb = h - Depth;
            var art = new Art(w, h);
            Func<float, float, float> outer = (x, y) => RR(x, y, w / 2f, hb / 2f, w / 2f - 0.5f, hb / 2f - 0.5f, 42f);
            Func<float, float, float> slab = (x, y) => RR(x, y, w / 2f, hb / 2f + Depth, w / 2f - 0.5f, hb / 2f - 0.5f, 42f);
            art.Fill(slab, Color.Lerp(line, Color.black, 0.4f));
            art.Fill(outer, line);
            art.Fill((x, y) => outer(x, y) + t, (x, y) =>
                y > hb - t - 18f ? lipColor : Color.Lerp(top, bottom, Mathf.Clamp01((y - t) / (hb * 0.62f))));
            art.Fill((x, y) => Mathf.Max(outer(x, y) + t + 1f, Mathf.Abs(outer(x, y) + t + 3.5f) - 1.8f),
                new Color(1, 1, 1, 0.6f));
            art.Fill((x, y) => Mathf.Max(outer(x, y) + t + 3f,
                    RR(x, y, w * 0.5f, t + 15f, w * 0.5f - 56f, 7f, 7f)), new Color(1, 1, 1, 0.55f));
            return art;
        }

        // ---- the sprites ----------------------------------------------------------------------

        private static Art StatPanel()
        {
            var art = Panel(960, 320, 48f, 17f, BlueTop, BlueBot, 26f);
            Paw(art, 960 - 70f, 320 - 56f, 26f, new Color(1f, 0.82f, 0.25f, 0.9f));
            return art;
        }

        private static Art ThresholdPanel() =>
            Panel(512, 960, 50f, 17f, BlueTop, BlueBot, 26f, 52f, Yellow);

        private static Art SettingsPanel() =>
            Panel(800, 600, 52f, 17f, BlueTop, BlueBot, 26f, 34f, Yellow);

        private static Art MenuPanel()
        {
            var art = Panel(1086, 1448, 64f, 20f, BlueTop, BlueBot, 34f, 70f, Yellow, 16f);
            Paw(art, 90f, 1448 - 96f, 34f, new Color(1f, 0.82f, 0.25f, 0.85f));
            Paw(art, 1086 - 90f, 1448 - 96f, 34f, new Color(1f, 0.82f, 0.25f, 0.85f));
            return art;
        }

        private static Art DirectionTile() => Panel(256, 256, 44f, 16f, BlueTop, BlueBot, 22f);

        private static Art NoticeBanner()
        {
            const int w = 1024, h = 240;
            var art = Panel(w, h, 44f, 15f, Hex("#ffae2b"), Hex("#ff6a00"), 20f, 0f, null, 16f, 0.34f, OrangeLine);
            // Folded ribbon ends: darker caps split from the body by a line, cut by the notches below.
            Func<float, float, float> body = (x, y) => RR(x, y, w / 2f, (h - Depth) / 2f, w / 2f - 0.5f, (h - Depth) / 2f - 0.5f, 44f);
            var cap = Color.Lerp(Hex("#ff6a00"), OrangeLine, 0.4f);
            art.Fill((x, y) => Mathf.Max(Mathf.Min(x - 70f, (w - 70f) - x), body(x, y) + 15f) , cap);
            art.Fill((x, y) => Mathf.Max(Mathf.Min(Mathf.Abs(x - 70f), Mathf.Abs(x - (w - 70f))) - 2f, body(x, y) + 15f), OrangeLine);
            // Fish-tail notches cut into both ends, kept inside the 107 px side borders.
            var left = new[] { new Vector2(-12, 60), new Vector2(58, h / 2f), new Vector2(-12, h - 60) };
            var right = new[] { new Vector2(w + 12, 60), new Vector2(w - 58, h / 2f), new Vector2(w + 12, h - 60) };
            art.Erase((x, y) => Mathf.Min(Triangle(new Vector2(x, y), left[0], left[1], left[2]),
                Triangle(new Vector2(x, y), right[0], right[1], right[2])));
            // Re-outline the notches so they read as part of the sticker.
            art.Fill((x, y) => Mathf.Min(Mathf.Abs(Triangle(new Vector2(x, y), left[0], left[1], left[2]) - 8f) - 5f,
                Mathf.Abs(Triangle(new Vector2(x, y), right[0], right[1], right[2]) - 8f) - 5f), OrangeLine);
            return art;
        }

        private static Art NoticeSmall() => Panel(640, 144, 36f, 13f, Hex("#ffae2b"), DeepOrange, 14f, 0f, null, 12f, 0.34f, OrangeLine);

        private static Art ActionButton() => Button(640, 200, Hex("#5df0ae"), Hex("#2bc383"), MintDeep, GreenLine);
        private static Art DangerButton() => Button(640, 200, Hex("#ff7280"), Hex("#ee4351"), RedDeep, RedLine);
        private static Art WoodButton() => Button(640, 200, Hex("#ffe36b"), Hex("#ffb12e"), Hex("#e8590c"), GoldLine);

        private static Art PortraitFrame()
        {
            const int s = 256;
            var art = new Art(s, s);
            Func<float, float, float> d = (x, y) => Circle(x, y, 128f, 128f, 127f);
            art.Fill(d, Ink);
            art.Fill((x, y) => Circle(x, y, 128f, 128f, 117f), (x, y) => y > 150f ? Hex("#ffb12e") : Yellow);
            art.Fill((x, y) => Mathf.Max(Circle(x, y, 128f, 128f, 111f), -Circle(x, y, 128f, 128f, 104f)), new Color(1, 1, 1, 0.55f));
            art.Fill((x, y) => Circle(x, y, 128f, 128f, 84f), Ink);
            art.Erase((x, y) => Circle(x, y, 128f, 128f, 74f));
            foreach (var angle in new[] { 40f, 140f, 220f, 320f })
            {
                var rad = angle * Mathf.Deg2Rad;
                art.Fill((x, y) => Circle(x, y, 128f + Mathf.Cos(rad) * 96f, 128f - Mathf.Sin(rad) * 96f, 6f),
                    new Color(1, 1, 1, 0.8f));
            }
            return art;
        }

        private static Art HeartArt(bool full)
        {
            const int s = 128;
            var art = new Art(s, s);
            const float scale = 84f;
            Func<float, float, float> d = (x, y) => Heart((x - 64f) / scale, (s - 20f - y) / scale) * scale;
            art.Fill(d, full ? RedLine : Ink);
            art.Fill((x, y) => d(x, y) + 9f, (x, y) => full ? (y > 70f ? RedDeep : Red) : Lilac);
            if (full)
                art.Fill((x, y) => Mathf.Max(d(x, y) + 11f, RR(x, y, 38f, 38f, 12f, 7f, 7f) ), new Color(1, 1, 1, 0.75f));
            return art;
        }

        private static Art GaugeTube()
        {
            const int w = 192, h = 768;
            var art = new Art(w, h);
            Func<float, float, float> outer = (x, y) => RR(x, y, w / 2f, h / 2f, w / 2f - 0.5f, h / 2f - 0.5f, 40f);
            art.Fill(outer, Ink);
            art.Fill((x, y) => outer(x, y) + 9f, (x, y) => (y < 66f || y > h - 66f) ? Yellow : Hex("#ffffff"));
            art.Fill((x, y) => Mathf.Max(outer(x, y) + 11f, Mathf.Abs(outer(x, y) + 14f) - 1.5f), new Color(1, 1, 1, 0.5f));
            // Cap shading and the black line between caps and glass.
            art.Fill((x, y) => Mathf.Max(outer(x, y) + 9f, Mathf.Abs(y - 66f) - 3f), Ink);
            art.Fill((x, y) => Mathf.Max(outer(x, y) + 9f, Mathf.Abs(y - (h - 66f)) - 3f), Ink);
            // Transparent window the fill shows through.
            Func<float, float, float> window = (x, y) => RR(x, y, w / 2f, h / 2f, w / 2f - 30f, h / 2f - 74f, 14f);
            art.Fill((x, y) => window(x, y) - 7f, Ink);
            art.Erase(window);
            foreach (var f in new[] { 0.2f, 0.4f, 0.6f, 0.8f })
            {
                var ty = 74f + (h - 148f) * f;
                art.Fill((x, y) => RR(x, y, w - 52f, ty, 22f, 3f, 3f), Ink);
            }
            return art;
        }

        private static Art GearArt()
        {
            const int s = 128;
            var art = new Art(s, s);
            Func<float, float, float> d = (x, y) =>
            {
                var dx = x - 64f; var dy = y - 64f;
                var angle = Mathf.Atan2(dy, dx);
                var tooth = Mathf.SmoothStep(0.15f, 0.55f, Mathf.Max(0f, Mathf.Cos(angle * 8f)));
                return Mathf.Sqrt(dx * dx + dy * dy) - (38f + 16f * tooth);
            };
            art.Fill(d, Ink);
            art.Fill((x, y) => d(x, y) + 8f, (x, y) => y > 70f ? Hex("#ffb12e") : Yellow);
            art.Fill((x, y) => Mathf.Max(d(x, y) + 10f, Mathf.Abs(Circle(x, y, 64f, 64f, 30f)) - 1.6f), new Color(1, 1, 1, 0.55f));
            art.Fill((x, y) => Circle(x, y, 64f, 64f, 17f), Ink);
            art.Erase((x, y) => Circle(x, y, 64f, 64f, 10f));
            return art;
        }

        private static Art SliderTrack()
        {
            const int w = 512, h = 48;
            var art = new Art(w, h);
            Func<float, float, float> d = (x, y) => RR(x, y, w / 2f, h / 2f, w / 2f - 0.5f, h / 2f - 0.5f, 24f);
            art.Fill(d, Ink);
            art.Fill((x, y) => d(x, y) + 5f, (x, y) => y > 30f ? Hex("#1b5fb0") : Navy);
            return art;
        }

        private static Art SliderFill()
        {
            const int w = 512, h = 48;
            var art = new Art(w, h);
            Func<float, float, float> d = (x, y) => RR(x, y, w / 2f, h / 2f, w / 2f - 0.5f, h / 2f - 0.5f, 24f);
            art.Fill(d, Ink);
            art.Fill((x, y) => d(x, y) + 5f, (x, y) => y > 30f ? MintDeep : Mint);
            art.Fill((x, y) => Mathf.Max(d(x, y) + 8f, RR(x, y, w / 2f, 14f, w / 2f - 26f, 3f, 3f)), new Color(1, 1, 1, 0.55f));
            return art;
        }

        private static Art SliderKnob()
        {
            const int s = 96;
            var art = new Art(s, s);
            art.Fill((x, y) => Circle(x, y, 48f, 48f, 46f), Ink);
            art.Fill((x, y) => Circle(x, y, 48f, 48f, 38f), (x, y) => y > 56f ? Hex("#ffb12e") : Yellow);
            art.Fill((x, y) => Circle(x, y, 33f, 31f, 8f), new Color(1, 1, 1, 0.8f));
            return art;
        }

        private static Art CardRim()
        {
            const int w = 256, h = 368;
            var art = new Art(w, h);
            Func<float, float, float> d = (x, y) => RR(x, y, w / 2f, h / 2f, w / 2f - 0.5f, h / 2f - 0.5f, 34f);
            art.Fill(d, Ink);
            art.Fill((x, y) => d(x, y) + 5f, (x, y) => y > h * 0.6f ? Hex("#c9d2e0") : Hex("#f4f7fb"));
            art.Erase((x, y) => d(x, y) + 19f);
            art.Fill((x, y) => Mathf.Max(d(x, y) + 19f, -(d(x, y) + 24f)), Ink);
            return art;
        }

        // ---- output ---------------------------------------------------------------------------

        private static readonly (string name, Func<Art> make, Vector4 border)[] Sprites =
        {
            ("StatPanel", StatPanel, new Vector4(52, 52, 52, 52)),
            ("PortraitFrame", PortraitFrame, Vector4.zero),
            ("HeartFull", () => HeartArt(true), Vector4.zero),
            ("HeartEmpty", () => HeartArt(false), Vector4.zero),
            ("ThresholdPanel", ThresholdPanel, new Vector4(58, 53, 58, 83)),
            ("GaugeTube", GaugeTube, new Vector4(53, 69, 53, 69)),
            ("NoticeBanner", NoticeBanner, new Vector4(107, 48, 107, 48)),
            ("NoticeSmall", NoticeSmall, new Vector4(83, 39, 83, 39)),
            ("ActionButton", ActionButton, new Vector4(39, 48, 39, 31)),
            ("DangerButton", DangerButton, new Vector4(39, 48, 39, 31)),
            ("WoodButton", WoodButton, new Vector4(39, 48, 39, 31)),
            ("DirectionTile", DirectionTile, new Vector4(46, 46, 46, 46)),
            ("SettingsGear", GearArt, Vector4.zero),
            ("SettingsPanel", SettingsPanel, new Vector4(62, 62, 62, 62)),
            ("SliderTrack", SliderTrack, new Vector4(26, 0, 26, 0)),
            ("SliderFill", SliderFill, new Vector4(26, 0, 26, 0)),
            ("SliderKnob", SliderKnob, Vector4.zero),
            ("CardRim", CardRim, new Vector4(36, 36, 36, 36)),
            ("MenuPanel", MenuPanel, new Vector4(80, 80, 80, 110)),
        };

        [MenuItem("CatFishSlap/Playtest/Generate UI Skin")]
        public static void Generate()
        {
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "Art", "UI", "V2"));
            Directory.CreateDirectory(folder);
            var rendered = new System.Collections.Generic.Dictionary<string, Art>();
            foreach (var sprite in Sprites)
            {
                var art = sprite.make();
                rendered[sprite.name] = art;
                var texture = art.ToTexture();
                File.WriteAllBytes(Path.Combine(folder, sprite.name + ".png"), texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }
            WritePreview(rendered);
            AssetDatabase.Refresh();
            Debug.Log("[CFS-UI-SKIN] Wrote " + Sprites.Length + " sprites and the preview sheet.");
        }

        // ---- preview --------------------------------------------------------------------------

        private static Color[] Sheet;
        private static int SheetW, SheetH;

        private static void WritePreview(System.Collections.Generic.Dictionary<string, Art> art)
        {
            SheetW = 1800; SheetH = 1500;
            Sheet = new Color[SheetW * SheetH];
            for (var y = 0; y < SheetH; y++)
            for (var x = 0; x < SheetW; x++)
                Sheet[y * SheetW + x] = ((x / 24 + y / 24) % 2 == 0) ? Hex("#2a3550") : Hex("#323e5c");
            var borders = new System.Collections.Generic.Dictionary<string, Vector4>();
            foreach (var sprite in Sprites) borders[sprite.name] = sprite.border;

            // Mock gameplay HUD: 9-slice stretched panels, as the game will draw them.
            Slice(art["StatPanel"], borders["StatPanel"], 40, 40, 340, 112, 14f);
            Blit(art["PortraitFrame"], 300, 44, 72, 72);
            for (var i = 0; i < 3; i++) Blit(art[i < 2 ? "HeartFull" : "HeartEmpty"], 70 + i * 40, 90, 36, 36);
            Slice(art["NoticeBanner"], borders["NoticeBanner"], 480, 60, 760, 96, 14f);
            Slice(art["NoticeSmall"], borders["NoticeSmall"], 480, 180, 460, 64, 14f);
            // Left: the threshold panel at its current in-game size (160 x 315) with both tubes where the
            // layout puts them. Right: a slimmer proposal (120 x 240) that wraps the tubes tightly.
            Slice(art["ThresholdPanel"], borders["ThresholdPanel"], 40, 190, 160, 315, 14f);
            Blit(art["GaugeTube"], 64, 262, 45, 183);
            Blit(art["GaugeTube"], 131, 262, 45, 183);
            Slice(art["ThresholdPanel"], borders["ThresholdPanel"], 280, 190, 120, 240, 14f);
            Blit(art["GaugeTube"], 292, 250, 40, 150);
            Blit(art["GaugeTube"], 348, 250, 40, 150);
            Slice(art["ActionButton"], borders["ActionButton"], 480, 280, 260, 70, 14f);
            Slice(art["DangerButton"], borders["DangerButton"], 760, 280, 260, 70, 14f);
            Slice(art["WoodButton"], borders["WoodButton"], 1040, 280, 260, 70, 14f);
            Slice(art["DirectionTile"], borders["DirectionTile"], 480, 380, 110, 110, 14f);
            Slice(art["DirectionTile"], borders["DirectionTile"], 610, 380, 110, 110, 14f);
            Slice(art["SliderTrack"], borders["SliderTrack"], 480, 520, 420, 34, 8f);
            Slice(art["SliderFill"], borders["SliderFill"], 480, 520, 260, 34, 8f);
            Blit(art["SliderKnob"], 724, 514, 46, 46);
            Blit(art["SettingsGear"], 940, 500, 64, 64);
            Slice(art["SettingsPanel"], borders["SettingsPanel"], 480, 600, 520, 330, 16f);
            Slice(art["MenuPanel"], borders["MenuPanel"], 1030, 600, 360, 520, 22f);
            Blit(art["CardRim"], 1420, 60, 150, 216);
            Blit(art["CardRim"], 1600, 60, 150, 216);
            // Raw sprites at their native size for close inspection.
            Blit(art["StatPanel"], 40, 650, 400, 133);
            Blit(art["HeartFull"], 40, 800, 128, 128);
            Blit(art["HeartEmpty"], 180, 800, 128, 128);
            Blit(art["PortraitFrame"], 320, 800, 128, 128);

            var texture = new Texture2D(SheetW, SheetH, TextureFormat.RGBA32, false);
            var flipped = new Color[Sheet.Length];
            for (var y = 0; y < SheetH; y++) Array.Copy(Sheet, y * SheetW, flipped, (SheetH - 1 - y) * SheetW, SheetW);
            texture.SetPixels(flipped);
            texture.Apply();
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "art", "preview_ui_v3.png"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static Color Sample(Art a, float u, float v)
        {
            var x = Mathf.Clamp(u * a.W - 0.5f, 0, a.W - 1.001f);
            var y = Mathf.Clamp(v * a.H - 0.5f, 0, a.H - 1.001f);
            int x0 = (int)x, y0 = (int)y;
            float fx = x - x0, fy = y - y0;
            Color Get(int px, int py) { var c = a.Px[py * a.W + px]; return new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a); }
            var top = Color.Lerp(Get(x0, y0), Get(x0 + 1, y0), fx);
            var bottom = Color.Lerp(Get(x0, y0 + 1), Get(x0 + 1, y0 + 1), fx);
            return Color.Lerp(top, bottom, fy);
        }

        private static void Put(int x, int y, Color premultiplied)
        {
            if (x < 0 || y < 0 || x >= SheetW || y >= SheetH || premultiplied.a <= 0f) return;
            var dst = Sheet[y * SheetW + x];
            Sheet[y * SheetW + x] = new Color(premultiplied.r + dst.r * (1 - premultiplied.a),
                premultiplied.g + dst.g * (1 - premultiplied.a), premultiplied.b + dst.b * (1 - premultiplied.a), 1);
        }

        private static void Blit(Art a, int x0, int y0, int w, int h)
        {
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                Put(x0 + x, y0 + y, Sample(a, (x + 0.5f) / w, (y + 0.5f) / h));
        }

        // Unity-style 9-slice: borders are in source pixels, displayed at 1/scale.
        private static void Slice(Art a, Vector4 border, int x0, int y0, int w, int h, float corner)
        {
            var scale = border.x <= 0 ? 1f : Mathf.Max(1f, Mathf.Max(border.x, border.w) / corner);
            float L = border.x / scale, B = border.y / scale, R = border.z / scale, T = border.w / scale;
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                float u, v;
                if (x < L) u = x * scale / a.W;
                else if (x >= w - R) u = (a.W - (w - x) * scale) / a.W;
                else u = (border.x + (x - L) / Mathf.Max(1f, w - L - R) * (a.W - border.x - border.z)) / a.W;
                if (y < T) v = y * scale / a.H;
                else if (y >= h - B) v = (a.H - (h - y) * scale) / a.H;
                else v = (border.w + (y - T) / Mathf.Max(1f, h - T - B) * (a.H - border.y - border.w)) / a.H;
                Put(x0 + x, y0 + y, Sample(a, u, v));
            }
        }
    }
}
