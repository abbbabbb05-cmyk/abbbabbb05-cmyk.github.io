// Görseller gelene kadar kodla çizilen yer tutucular (hayvan kuklaları, binalar, ağaçlar, simgeler).
// ChatGPT görseli Resources/Art altına konunca bu çizimlerin yerini otomatik olarak alır.
using System;
using DededenKalma.Core;
using UnityEngine;

namespace DededenKalma
{
    public static class Placeholders
    {
        // ------------------------------------------------------------------ Kukla oluşturucu
        sealed class RigBuilder
        {
            readonly Paint p;
            readonly RigDef def = new RigDef();
            int cx = 2, cy = 2, rowH;

            public RigBuilder(int size, float ppu) { p = new Paint(size, size); def.ppu = ppu; }

            /// <summary>w×h boyutlu bölge ayırır, draw(paint, x0, y0) ile çizer ve parçayı ekler.</summary>
            public void Part(string name, string parent, string role, int w, int h, float pivotX, float pivotY, float ox, float oy, int order, Action<Paint, float, float> draw)
            {
                if (cx + w + 2 > p.W) { cx = 2; cy += rowH + 3; rowH = 0; }
                if (cy + h + 2 > p.H) throw new InvalidOperationException("Rig atlası doldu: " + name);
                draw(p, cx, cy);
                def.parts.Add(new RigPart { name = name, parent = parent, role = role, x = cx, y = cy, w = w, h = h, px = pivotX, py = pivotY, ox = ox, oy = oy, order = order });
                cx += w + 3;
                rowH = Mathf.Max(rowH, h);
            }

            public RigDef Finish(string name)
            {
                p.Grain(0.035f, name.GetHashCode());
                def.Tex = p.ToTexture("PH_" + name);
                def.texture = "placeholder:" + name;
                return def;
            }
        }

        static Color H(string hex) => Paint.Hex(hex);

        // ------------------------------------------------------------------ Hayvanlar
        public static RigDef AnimalRig(string breedId)
        {
            var b = Defs.Breed(breedId);
            switch (b.Species)
            {
                case Species.Cow: return Cow(breedId);
                case Species.Sheep: return Sheep(breedId);
                case Species.Chicken: return Chicken(breedId);
                case Species.Goose: return Goose(breedId);
                default: return Dog(breedId);
            }
        }

        static RigDef Cow(string id)
        {
            Color body, legs, head, accent = H("#f2efe8"); bool patches = false, whiteFace = false, whiteBelly = false;
            switch (id)
            {
                case "cow.dak": body = H("#7d3a22"); legs = H("#6a311d"); head = H("#7d3a22"); break;
                case "cow.jersey": body = H("#b9844f"); legs = H("#8f6238"); head = H("#9c6b3f"); break;
                case "cow.simental": body = H("#b4592e"); legs = H("#efe8dc"); head = H("#f1ebe0"); whiteFace = true; whiteBelly = true; break;
                case "cow.holstein": body = H("#f3f1ec"); legs = H("#f3f1ec"); head = H("#26221f"); patches = true; break;
                default: body = H("#2a2523"); legs = H("#221e1c"); head = H("#2a2523"); break;
            }
            var hoof = H("#2b241f"); var horn = H("#d9ccb0"); var nose = H("#d99a8f"); var udder = H("#e8a9a0");
            var rb = new RigBuilder(512, 100);
            Action<Paint, float, float> leg(bool far) => (p, x, y) =>
            {
                var c = far ? Paint.Darken(legs, 0.18f) : legs;
                p.RoundRect(x + 6, y + 10, 22, 84, 9, c);
                if (patches) p.RoundRect(x + 6, y + 50, 22, 40, 9, far ? H("#1f1b19") : H("#26221f"), 0.1f, 1.2f);
                p.RoundRect(x + 5, y + 2, 24, 14, 4, hoof);
            };
            rb.Part("leg_bf", "body", "leg_bf", 34, 96, 17, 90, -62, -38, 0, leg(true));
            rb.Part("leg_ff", "body", "leg_ff", 34, 96, 17, 90, 62, -38, 0, leg(true));
            rb.Part("ear_f", "head", "ear", 40, 22, 34, 11, 14, 14, 1, (p, x, y) => p.Ellipse(x + 20, y + 11, 18, 8, Paint.Darken(head, 0.2f), 0.2f, 1.4f, -0.25f));
            rb.Part("tail", "body", "tail", 22, 100, 11, 96, -112, 38, 2, (p, x, y) =>
            {
                p.Line(new Vector2(x + 11, y + 94), new Vector2(x + 11, y + 22), 6, Paint.Darken(body, 0.1f));
                p.Ellipse(x + 11, y + 14, 8, 14, patches ? H("#26221f") : Paint.Darken(body, 0.35f));
            });
            rb.Part("body", "", "body", 240, 140, 120, 70, 0, 128, 3, (p, x, y) =>
            {
                p.Ellipse(x + 120, y + 74, 116, 62, body, 0.25f, 2f);
                if (patches)
                {
                    p.Ellipse(x + 70, y + 92, 36, 26, H("#26221f"), 0.15f, 0.8f, 0.4f);
                    p.Ellipse(x + 150, y + 70, 42, 30, H("#26221f"), 0.15f, 0.8f, -0.3f);
                    p.Ellipse(x + 190, y + 104, 20, 16, H("#26221f"), 0.15f, 0.8f);
                }
                if (whiteBelly) p.Ellipse(x + 120, y + 30, 84, 20, accent, 0.1f, 0.8f);
                p.Ellipse(x + 82, y + 16, 22, 14, udder, 0.2f, 1.2f);
            });
            rb.Part("leg_bn", "body", "leg_bn", 34, 96, 17, 90, -82, -42, 4, leg(false));
            rb.Part("leg_fn", "body", "leg_fn", 34, 96, 17, 90, 80, -42, 4, leg(false));
            rb.Part("head", "body", "head", 104, 86, 18, 52, 104, 26, 5, (p, x, y) =>
            {
                p.Line(new Vector2(x + 40, y + 66), new Vector2(x + 30, y + 84), 7, horn);
                p.Line(new Vector2(x + 52, y + 66), new Vector2(x + 64, y + 84), 7, horn);
                p.Ellipse(x + 48, y + 48, 34, 28, head, 0.22f, 1.8f, -0.5f);
                p.Ellipse(x + 80, y + 26, 22, 18, whiteFace ? accent : (patches ? H("#f3f1ec") : Paint.Darken(head, -0.1f)), 0.18f, 1.6f);
                p.Ellipse(x + 92, y + 22, 7, 5, nose, 0.1f, 0.8f);
                p.Circle(x + 56, y + 52, 4.5f, H("#120f0e"), 0f, 0f);
                p.Circle(x + 57, y + 54, 1.6f, Color.white, 0f, 0f);
                if (whiteFace) p.Ellipse(x + 50, y + 50, 24, 20, accent, 0.1f, 0f, -0.5f);
            });
            rb.Part("ear_n", "head", "ear", 40, 22, 34, 11, 18, 8, 6, (p, x, y) => p.Ellipse(x + 20, y + 11, 18, 8, head, 0.2f, 1.4f, 0.2f));
            return rb.Finish(id);
        }

        static RigDef Sheep(string id)
        {
            Color wool = H("#ece6d8"), face = H("#efe9de"), legs = H("#3c332c"); bool eyeRings = false, darkMuzzle = false;
            switch (id)
            {
                case "sheep.akkaraman": wool = H("#e7dfcd"); face = H("#e9e1d2"); darkMuzzle = true; break;
                case "sheep.kivircik": wool = H("#efe9dc"); face = H("#f2ece0"); break;
                case "sheep.merinos": wool = H("#e3dccb"); face = H("#f0eadf"); break;
                case "sheep.sakiz": wool = H("#f4f0e6"); face = H("#f5f1e8"); eyeRings = true; break;
            }
            var rb = new RigBuilder(512, 100);
            Action<Paint, float, float> leg(bool far) => (p, x, y) =>
            {
                p.RoundRect(x + 5, y + 2, 14, 56, 6, far ? Paint.Darken(legs, 0.2f) : legs);
            };
            rb.Part("leg_bf", "body", "leg_bf", 24, 60, 12, 56, -34, -24, 0, leg(true));
            rb.Part("leg_ff", "body", "leg_ff", 24, 60, 12, 56, 38, -24, 0, leg(true));
            rb.Part("tail", "body", "tail", 24, 40, 12, 36, -72, 14, 1, (p, x, y) => p.Ellipse(x + 12, y + 18, 10, 17, wool));
            rb.Part("body", "", "body", 160, 104, 80, 50, 0, 80, 2, (p, x, y) =>
            {
                var shade = Paint.Darken(wool, 0.12f);
                p.Ellipse(x + 80, y + 52, 74, 44, shade, 0.2f, 2f);
                for (int i = 0; i < 14; i++)
                {
                    float a = i / 14f * Mathf.PI * 2f;
                    p.Circle(x + 80 + Mathf.Cos(a) * 58, y + 52 + Mathf.Sin(a) * 30, 18, wool, 0.25f, 1.4f);
                }
                p.Ellipse(x + 80, y + 56, 60, 32, wool, 0.25f, 0f);
            });
            rb.Part("leg_bn", "body", "leg_bn", 24, 60, 12, 56, -48, -28, 3, leg(false));
            rb.Part("leg_fn", "body", "leg_fn", 24, 60, 12, 56, 50, -28, 3, leg(false));
            rb.Part("head", "body", "head", 76, 64, 14, 34, 66, 20, 4, (p, x, y) =>
            {
                p.Ellipse(x + 40, y + 30, 26, 18, face, 0.22f, 1.6f, -0.45f);
                if (darkMuzzle) p.Ellipse(x + 58, y + 18, 11, 9, H("#3b302a"), 0.1f, 0.6f);
                if (eyeRings) p.Circle(x + 44, y + 36, 7, H("#2a2522"), 0f, 0f);
                p.Circle(x + 44, y + 36, 3.4f, H("#120f0e"), 0f, 0f);
                p.Circle(x + 30, y + 46, 12, wool, 0.2f, 1.2f);
            });
            rb.Part("ear", "head", "ear", 34, 18, 28, 9, 14, 4, 5, (p, x, y) => p.Ellipse(x + 17, y + 9, 15, 6, eyeRings ? H("#2a2522") : Paint.Darken(face, 0.1f), 0.2f, 1.2f, -0.4f));
            return rb.Finish(id);
        }

        static RigDef Chicken(string id)
        {
            Color body = H("#9a5a32"), wing = H("#7b4426"), tail = H("#3d2a1f"); bool rooster = false;
            switch (id)
            {
                case "chicken.koy": body = H("#a8743f"); wing = H("#8a5a2e"); tail = H("#2f2a24"); break;
                case "chicken.atak": body = H("#8e4f2a"); wing = H("#73401f"); tail = H("#5c3218"); break;
                case "chicken.lohmann": body = H("#b06a3a"); wing = H("#97552c"); tail = H("#e8dcc8"); break;
                case "chicken.denizli": body = H("#1f1d1c"); wing = H("#2c2a28"); tail = H("#141313"); rooster = true; break;
            }
            var legC = H("#e0a93a"); var comb = H("#cf2e2e"); var beak = H("#e8b23a");
            var rb = new RigBuilder(256, 100);
            rb.Part("leg_f", "body", "leg_f", 16, 30, 8, 28, 6, -14, 0, (p, x, y) => { p.Line(new Vector2(x + 8, y + 28), new Vector2(x + 8, y + 4), 3.5f, Paint.Darken(legC, 0.15f)); p.Line(new Vector2(x + 2, y + 3), new Vector2(x + 14, y + 3), 3, Paint.Darken(legC, 0.15f)); });
            rb.Part("tail", "body", "tail", 46, 56, 40, 14, -22, 6, 1, (p, x, y) =>
            {
                float s = rooster ? 1.3f : 1f;
                p.Ellipse(x + 22, y + 32, 13 * s, 24 * s, tail, 0.2f, 1.2f, 0.5f);
                if (rooster) p.Ellipse(x + 14, y + 26, 8, 22, H("#2f5a3a"), 0.2f, 1f, 0.8f);
            });
            rb.Part("body", "", "body", 74, 56, 37, 24, 0, 40, 2, (p, x, y) =>
            {
                p.Ellipse(x + 36, y + 28, 30, 22, body, 0.25f, 1.6f);
                if (rooster) p.Ellipse(x + 54, y + 36, 14, 16, H("#b5371f"), 0.2f, 1f);
            });
            rb.Part("leg_n", "body", "leg_n", 16, 30, 8, 28, -2, -16, 3, (p, x, y) => { p.Line(new Vector2(x + 8, y + 28), new Vector2(x + 8, y + 4), 3.5f, legC); p.Line(new Vector2(x + 2, y + 3), new Vector2(x + 14, y + 3), 3, legC); });
            rb.Part("wing", "body", "wing", 44, 30, 36, 20, 8, 6, 4, (p, x, y) => p.Ellipse(x + 22, y + 15, 20, 12, wing, 0.25f, 1.4f, -0.2f));
            rb.Part("head", "body", "head", 40, 44, 10, 8, 24, 12, 5, (p, x, y) =>
            {
                float s = rooster ? 1.25f : 1f;
                p.Ellipse(x + 18, y + 32, 7 * s, 9 * s, comb, 0.15f, 0.8f);
                p.Ellipse(x + 16, y + 20, 11, 12, rooster ? H("#b5371f") : body, 0.22f, 1.2f);
                p.Polygon(new[] { new Vector2(x + 25, y + 22), new Vector2(x + 36, y + 19), new Vector2(x + 25, y + 15) }, beak);
                p.Ellipse(x + 22, y + 10, 4, 6 * s, comb, 0.1f, 0.6f);
                p.Circle(x + 19, y + 23, 2.2f, H("#111111"), 0f, 0f);
            });
            return rb.Finish(id);
        }

        static RigDef Goose(string id)
        {
            Color body = H("#efede6"), wing = H("#dcd8cd");
            switch (id)
            {
                case "goose.kars": body = H("#d9d4c8"); wing = H("#a39c8e"); break;
                case "goose.toulouse": body = H("#8f8a82"); wing = H("#6d6862"); break;
                case "goose.embden": body = H("#f6f4ee"); wing = H("#e6e2d8"); break;
            }
            var orange = H("#e88b2a");
            var rb = new RigBuilder(256, 100);
            rb.Part("leg_f", "body", "leg_f", 18, 34, 9, 32, 4, -20, 0, (p, x, y) => { p.Line(new Vector2(x + 9, y + 32), new Vector2(x + 9, y + 6), 4, Paint.Darken(orange, 0.15f)); p.Ellipse(x + 11, y + 4, 8, 3.5f, Paint.Darken(orange, 0.15f), 0f, 0.6f); });
            rb.Part("body", "", "body", 120, 74, 56, 34, 0, 52, 1, (p, x, y) =>
            {
                p.Ellipse(x + 56, y + 36, 50, 30, body, 0.25f, 1.8f, 0.08f);
                p.Polygon(new[] { new Vector2(x + 8, y + 44), new Vector2(x + 2, y + 54), new Vector2(x + 20, y + 46) }, body);
            });
            rb.Part("leg_n", "body", "leg_n", 18, 34, 9, 32, -6, -22, 2, (p, x, y) => { p.Line(new Vector2(x + 9, y + 32), new Vector2(x + 9, y + 6), 4, orange); p.Ellipse(x + 11, y + 4, 8, 3.5f, orange, 0f, 0.6f); });
            rb.Part("wing", "body", "wing", 76, 40, 64, 26, 12, 6, 3, (p, x, y) => p.Ellipse(x + 38, y + 20, 34, 15, wing, 0.25f, 1.4f, -0.12f));
            rb.Part("neck", "body", "neck", 52, 92, 14, 8, 40, 12, 4, (p, x, y) =>
            {
                p.Line(new Vector2(x + 14, y + 8), new Vector2(x + 18, y + 70), 15, body);
                p.Ellipse(x + 24, y + 76, 13, 11, body, 0.22f, 1.4f);
                p.Polygon(new[] { new Vector2(x + 33, y + 80), new Vector2(x + 50, y + 74), new Vector2(x + 33, y + 70) }, orange);
                p.Circle(x + 27, y + 80, 2.2f, H("#151515"), 0f, 0f);
            });
            return rb.Finish(id);
        }

        static RigDef Dog(string id)
        {
            Color body = H("#8a6a4a"), head = H("#8a6a4a"), mask = H("#8a6a4a");
            switch (id)
            {
                case "dog.kangal": body = H("#c9a46d"); head = H("#c9a46d"); mask = H("#2a2420"); break;
                case "dog.akbas": body = H("#eee8dc"); head = H("#eee8dc"); mask = H("#e3dccd"); break;
                case "dog.karabas": body = H("#c4a06a"); head = H("#2e2925"); mask = H("#2e2925"); break;
                default: body = H("#8a6a4a"); head = H("#8a6a4a"); mask = H("#5f4630"); break;
            }
            var rb = new RigBuilder(256, 100);
            Action<Paint, float, float> leg(bool far) => (p, x, y) => p.RoundRect(x + 4, y + 2, 16, 58, 7, far ? Paint.Darken(body, 0.2f) : body);
            rb.Part("leg_bf", "body", "leg_bf", 24, 62, 12, 56, -40, -18, 0, leg(true));
            rb.Part("leg_ff", "body", "leg_ff", 24, 62, 12, 56, 42, -18, 0, leg(true));
            rb.Part("tail", "body", "tail", 46, 46, 6, 8, -58, 12, 1, (p, x, y) => p.Line(new Vector2(x + 6, y + 8), new Vector2(x + 36, y + 38), 10, Paint.Darken(body, 0.06f)));
            rb.Part("body", "", "body", 140, 70, 70, 34, 0, 72, 2, (p, x, y) => p.Ellipse(x + 70, y + 36, 64, 28, body, 0.25f, 1.8f));
            rb.Part("leg_bn", "body", "leg_bn", 24, 62, 12, 56, -50, -22, 3, leg(false));
            rb.Part("leg_fn", "body", "leg_fn", 24, 62, 12, 56, 52, -22, 3, leg(false));
            rb.Part("head", "body", "head", 76, 66, 12, 24, 58, 18, 4, (p, x, y) =>
            {
                p.Ellipse(x + 30, y + 34, 22, 20, head, 0.22f, 1.6f);
                p.Ellipse(x + 54, y + 24, 16, 11, mask, 0.18f, 1.4f);
                p.Circle(x + 69, y + 27, 4, H("#151515"), 0f, 0f);
                p.Circle(x + 38, y + 40, 3.4f, H("#151515"), 0f, 0f);
            });
            rb.Part("ear", "head", "ear", 26, 34, 13, 30, 22, 46, 5, (p, x, y) => p.Ellipse(x + 13, y + 16, 10, 16, Paint.Darken(id == "dog.akbas" ? body : mask, 0.05f), 0.2f, 1.2f, 0.15f));
            return rb.Finish(id);
        }

        // ------------------------------------------------------------------ İnsan
        public static RigDef HumanRig(string id)
        {
            Color skin = H("#d8a47c"), shirt = H("#cdbf9c"), vest = H("#4b4a40"), pants = H("#394150"), boots = H("#2a2624"), cap = H("#3a3834"), hair = H("#2b2420");
            bool scarf = false, small = false;
            switch (id)
            {
                case "zeynep": shirt = H("#8c3b3b"); vest = H("#6b2e2e"); pants = H("#4b3f5c"); cap = H("#e5d6b8"); scarf = true; break;
                case "elif": shirt = H("#d9824a"); vest = H("#d9824a"); pants = H("#3f5a7a"); small = true; break;
                case "ali": shirt = H("#4f7d5a"); vest = H("#4f7d5a"); pants = H("#3d4656"); small = true; break;
            }
            var rb = new RigBuilder(256, small ? 135 : 100);
            Action<Paint, float, float> leg(bool far) => (p, x, y) =>
            {
                var c = far ? Paint.Darken(pants, 0.2f) : pants;
                p.RoundRect(x + 4, y + 12, 20, 70, 8, c);
                p.RoundRect(x + 2, y + 2, 28, 18, 6, far ? Paint.Darken(boots, 0.15f) : boots);
            };
            Action<Paint, float, float> arm(bool far) => (p, x, y) =>
            {
                p.RoundRect(x + 3, y + 14, 16, 54, 8, far ? Paint.Darken(shirt, 0.2f) : shirt);
                p.Circle(x + 11, y + 10, 8, far ? Paint.Darken(skin, 0.15f) : skin, 0.15f, 1f);
            };
            rb.Part("arm_f", "body", "arm_f", 22, 70, 11, 64, 6, 64, 0, arm(true));
            rb.Part("leg_f", "", "leg_f", 32, 84, 14, 80, 6, 82, 1, leg(true));
            rb.Part("leg_n", "", "leg_n", 32, 84, 14, 80, -6, 82, 2, leg(false));
            rb.Part("body", "", "body", 64, 76, 32, 4, 0, 78, 3, (p, x, y) =>
            {
                p.RoundRect(x + 6, y + 2, 52, 72, 16, shirt);
                if (!scarf) p.RoundRect(x + 8, y + 4, 48, 60, 12, vest, 0.1f, 1.2f);
                p.Rect(x + 8, y + 4, 48, 6, Paint.Darken(pants, 0.1f));
            });
            rb.Part("head", "body", "head", 56, 64, 26, 4, 2, 70, 4, (p, x, y) =>
            {
                p.Ellipse(x + 28, y + 26, 18, 22, skin, 0.18f, 1.4f);
                if (scarf)
                {
                    p.Ellipse(x + 28, y + 34, 24, 26, cap, 0.2f, 1.4f);
                    p.Ellipse(x + 30, y + 24, 14, 16, skin, 0.12f, 0.8f);
                }
                else
                {
                    if (small) p.Ellipse(x + 26, y + 40, 20, 12, hair, 0.2f, 1f);
                    else
                    {
                        p.Ellipse(x + 28, y + 42, 20, 9, cap, 0.2f, 1.2f);
                        p.RoundRect(x + 30, y + 36, 24, 6, 3, Paint.Darken(cap, 0.15f));
                        p.Ellipse(x + 28, y + 14, 15, 8, Paint.Mul(hair, 1.2f), 0.1f, 0f);
                    }
                }
                p.Circle(x + 36, y + 28, 2.4f, H("#1a1412"), 0f, 0f);
            });
            rb.Part("arm_n", "body", "arm_n", 22, 70, 11, 64, -6, 64, 5, arm(false));
            return rb.Finish("human_" + id);
        }

        // ------------------------------------------------------------------ Binalar ve objeler
        static Texture2D Make(string name, int w, int h, Action<Paint> draw)
        {
            var p = new Paint(w, h);
            draw(p);
            p.Grain(0.03f, name.GetHashCode());
            return p.ToTexture("PH_" + name);
        }

        static void Roof(Paint p, float x, float y, float w, float h, Color c)
        {
            p.Polygon(new[] { new Vector2(x - 10, y), new Vector2(x + w * 0.5f, y + h), new Vector2(x + w + 10, y) }, c, 0.25f);
            for (int i = 1; i < 6; i++)
            {
                float t = i / 6f;
                p.Line(new Vector2(x - 10 + (w * 0.5f + 10) * t, y + h * t), new Vector2(x + w + 10 - (w * 0.5f + 10) * t, y + h * t), 2f, Paint.Darken(c, 0.22f));
            }
        }

        public static Texture2D House() => Make("house", 512, 440, p =>
        {
            var stone = H("#8d8172"); var wall = H("#7fa3c8"); var wood = H("#6b4a2f"); var roof = H("#b0533a"); var glass = H("#2d3b4a");
            p.RoundRect(40, 0, 432, 150, 6, stone, 0.25f, 2f);
            for (int i = 0; i < 26; i++) p.RoundRect(50 + (i * 37) % 400, 10 + (i * 53) % 120, 30, 16, 4, Paint.Darken(stone, 0.12f), 0.1f, 0.6f);
            p.RoundRect(52, 150, 408, 150, 4, wall, 0.18f, 2f);
            p.RoundRect(52, 140, 408, 16, 2, wood);
            for (int i = 0; i < 4; i++) p.RoundRect(86 + i * 100, 190, 54, 70, 4, glass, 0.3f, 3f);
            for (int i = 0; i < 4; i++) p.Rect(86 + i * 100, 222, 54, 4, wood);
            p.RoundRect(210, 0, 92, 120, 6, wood, 0.25f, 2.5f);
            p.Circle(288, 60, 4, H("#d9b25a"), 0f, 0f);
            p.RoundRect(60, 152, 392, 10, 2, Paint.Darken(wood, 0.1f));
            for (int i = 0; i < 20; i++) p.Rect(64 + i * 20, 160, 5, 36, wood);
            p.Rect(60, 194, 392, 6, wood);
            Roof(p, 40, 300, 432, 130, roof);
            p.RoundRect(380, 360, 30, 70, 3, H("#7a6e62"));
        });

        public static Texture2D Barn(int level) => Make("barn" + level, 512, 400, p =>
        {
            var wood = level == 0 ? H("#7a6450") : level == 3 ? H("#c9c3b8") : H("#8f5a38");
            var dark = Paint.Darken(wood, 0.3f); var roof = level == 3 ? H("#5a6470") : level == 0 ? H("#7d6a5a") : H("#9d4a35");
            float w = 300 + level * 50;
            float x = (512 - w) * 0.5f;
            p.RoundRect(x, 0, w, 210, 4, wood, 0.2f, 2f);
            for (float i = x + 18; i < x + w - 6; i += 22) p.Line(new Vector2(i, 4), new Vector2(i, 206), 2, dark);
            p.RoundRect(256 - 60, 0, 120, 150, 6, dark, 0.2f, 2f);
            p.Line(new Vector2(256 - 56, 6), new Vector2(256 + 56, 144), 6, wood);
            p.Line(new Vector2(256 + 56, 6), new Vector2(256 - 56, 144), 6, wood);
            p.RoundRect(256 - 34, 168, 68, 30, 4, H("#e0c46a"), 0.2f, 2f);
            Roof(p, x, 210, w, 150, roof);
            if (level == 0)
            {
                p.Polygon(new[] { new Vector2(x + w * 0.62f, 300), new Vector2(x + w * 0.78f, 250), new Vector2(x + w * 0.7f, 228) }, H("#3a2e26"));
                p.Line(new Vector2(x + 20, 150), new Vector2(x + 70, 120), 4, dark);
            }
        });

        public static Texture2D Coop(int level) => Make("coop" + level, 320, 260, p =>
        {
            var wood = level == 0 ? H("#8a7560") : H("#a06b45"); var roof = level == 0 ? H("#6f655c") : H("#8c4b36");
            float w = 170 + level * 40, x = (320 - w) * 0.5f;
            p.RoundRect(x, 20, w, 120, 4, wood, 0.2f, 2f);
            p.RoundRect(x - 4, 0, 14, 30, 2, Paint.Darken(wood, 0.3f));
            p.RoundRect(x + w - 10, 0, 14, 30, 2, Paint.Darken(wood, 0.3f));
            p.RoundRect(160 - 22, 20, 44, 60, 4, H("#2e2620"));
            p.Polygon(new[] { new Vector2(150, 20), new Vector2(190, 20), new Vector2(210, 0), new Vector2(130, 0) }, Paint.Darken(wood, 0.15f));
            Roof(p, x, 140, w, 90, roof);
        });

        public static Texture2D Shed() => Make("shed", 300, 240, p =>
        {
            var wood = H("#7d6a55");
            p.RoundRect(30, 0, 240, 130, 4, wood, 0.2f, 2f);
            for (int i = 40; i < 266; i += 18) p.Line(new Vector2(i, 4), new Vector2(i, 126), 2, Paint.Darken(wood, 0.25f));
            p.RoundRect(110, 0, 80, 100, 4, Paint.Darken(wood, 0.3f));
            for (int i = 0; i < 3; i++) p.RoundRect(200 + i * 18, 4, 18, 26, 4, H("#cdb98e"), 0.2f, 1.2f);
            Roof(p, 30, 130, 240, 80, H("#6d6158"));
        });

        public static Texture2D DogHouse() => Make("doghouse", 160, 140, p =>
        {
            var wood = H("#946a46");
            p.RoundRect(20, 0, 120, 80, 4, wood, 0.2f, 2f);
            p.Ellipse(80, 30, 24, 30, H("#2a211b"), 0f, 1f);
            Roof(p, 20, 80, 120, 50, H("#8a4434"));
        });

        public static Texture2D Poplar() => Make("poplar", 160, 512, p =>
        {
            p.RoundRect(72, 0, 16, 120, 6, H("#6b5a48"));
            var g = H("#5e7d3a");
            for (int i = 0; i < 18; i++)
            {
                float t = i / 17f;
                p.Ellipse(80 + Mathf.Sin(i * 2.3f) * 10, 90 + t * 390, 34 - t * 18 + Mathf.Sin(i) * 4, 40, Paint.Mul(g, 0.85f + 0.3f * ((i * 37) % 10) / 10f), 0.25f, 1.2f);
            }
        });

        public static Texture2D Walnut() => Make("walnut", 400, 400, p =>
        {
            p.RoundRect(185, 0, 30, 150, 10, H("#5e4a3a"));
            p.Line(new Vector2(200, 120), new Vector2(130, 200), 14, H("#5e4a3a"));
            p.Line(new Vector2(200, 130), new Vector2(280, 210), 14, H("#5e4a3a"));
            var g = H("#4f6e33");
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f, r = 40 + (i * 53 % 100);
                p.Circle(200 + Mathf.Cos(a) * r * 1.2f, 250 + Mathf.Sin(a) * r * 0.75f, 52, Paint.Mul(g, 0.8f + 0.35f * ((i * 17) % 10) / 10f), 0.28f, 1.2f);
            }
        });

        public static Texture2D Fence() => Make("fence", 256, 80, p =>
        {
            var w = H("#8b6c4c");
            for (int i = 0; i < 4; i++) p.RoundRect(10 + i * 76, 0, 14, 76, 3, w, 0.2f, 1.4f);
            p.RoundRect(0, 26, 256, 10, 2, Paint.Darken(w, 0.1f));
            p.RoundRect(0, 52, 256, 10, 2, Paint.Darken(w, 0.05f));
        });

        public static Texture2D Haystack() => Make("hay", 220, 160, p =>
        {
            var h = H("#d8b24f");
            p.Ellipse(110, 70, 100, 68, h, 0.3f, 2f);
            for (int i = 0; i < 40; i++) p.Line(new Vector2(20 + i * 4.5f, 20 + (i * 13) % 60), new Vector2(26 + i * 4.5f, 60 + (i * 29) % 70), 1.5f, Paint.Darken(h, 0.2f));
        });

        public static Texture2D Trough() => Make("trough", 220, 80, p =>
        {
            p.RoundRect(10, 0, 200, 60, 10, H("#7a6a5a"), 0.2f, 2f);
            p.RoundRect(18, 40, 184, 16, 6, H("#c9a85a"), 0.1f, 1f);
        });

        public static Texture2D MilkCans() => Make("cans", 160, 140, p =>
        {
            for (int i = 0; i < 3; i++)
            {
                float x = 30 + i * 48;
                p.RoundRect(x - 18, 0, 36, 96 - i * 8, 8, H("#b9c0c4"), 0.3f, 1.6f);
                p.RoundRect(x - 10, 96 - i * 8, 20, 16, 4, H("#9aa1a6"), 0.3f, 1.4f);
            }
        });

        public static Texture2D Bush() => Make("bush", 200, 140, p =>
        {
            var g = H("#587a38");
            for (int i = 0; i < 9; i++) p.Circle(40 + i * 15, 50 + Mathf.Sin(i * 1.7f) * 20, 34, Paint.Mul(g, 0.85f + 0.05f * (i % 4)), 0.3f, 1.2f);
        });

        public static Texture2D Sign() => Make("sign", 160, 200, p =>
        {
            p.RoundRect(72, 0, 16, 150, 4, H("#6b4f36"));
            p.Polygon(new[] { new Vector2(20, 120), new Vector2(130, 120), new Vector2(152, 150), new Vector2(130, 180), new Vector2(20, 180) }, H("#c9a46a"));
        });

        public static Texture2D Well() => Make("well", 200, 220, p =>
        {
            p.RoundRect(30, 0, 140, 70, 10, H("#8d8172"), 0.25f, 2f);
            p.RoundRect(40, 70, 12, 100, 3, H("#6b4a2f"));
            p.RoundRect(148, 70, 12, 100, 3, H("#6b4a2f"));
            Roof(p, 30, 160, 140, 50, H("#9d4a35"));
        });

        public static Texture2D Tractor() => Make("tractor", 300, 220, p =>
        {
            p.Circle(80, 70, 66, H("#2b2b2b"), 0.2f, 2f);
            p.Circle(80, 70, 30, H("#b8402e"), 0.2f, 1.5f);
            p.RoundRect(110, 70, 150, 70, 10, H("#c2412f"), 0.2f, 2f);
            p.RoundRect(90, 120, 90, 90, 8, H("#3d4b55"), 0.2f, 2f);
            p.Circle(240, 40, 36, H("#2b2b2b"), 0.2f, 2f);
        });

        public static Texture2D Pickup() => Make("pickup", 360, 180, p =>
        {
            p.RoundRect(20, 40, 320, 70, 14, H("#6f8a9c"), 0.2f, 2f);
            p.RoundRect(180, 100, 120, 60, 14, H("#6f8a9c"), 0.2f, 2f);
            p.RoundRect(196, 110, 90, 40, 8, H("#26323b"), 0.3f, 2f);
            p.Circle(80, 40, 30, H("#222"), 0.2f, 2f);
            p.Circle(270, 40, 30, H("#222"), 0.2f, 2f);
        });

        public static Texture2D Moto() => Make("moto", 220, 150, p =>
        {
            p.Circle(50, 40, 34, H("#222"), 0.2f, 2f);
            p.Circle(170, 40, 34, H("#222"), 0.2f, 2f);
            p.Polygon(new[] { new Vector2(50, 50), new Vector2(110, 100), new Vector2(170, 50), new Vector2(120, 60) }, H("#a8322a"));
            p.RoundRect(80, 90, 60, 18, 8, H("#3a3a3a"));
            p.Line(new Vector2(160, 60), new Vector2(150, 120), 6, H("#555"));
        });

        public static Texture2D Bubble(string kind) => Make("bubble_" + kind, 96, 110, p =>
        {
            p.Circle(48, 62, 42, H("#fbfaf6"), 0.12f, 2.4f);
            p.Polygon(new[] { new Vector2(36, 26), new Vector2(48, 2), new Vector2(60, 26) }, H("#fbfaf6"), 0f);
            switch (kind)
            {
                case "sick": p.RoundRect(40, 38, 16, 48, 3, H("#c8372d")); p.RoundRect(24, 54, 48, 16, 3, H("#c8372d")); break;
                case "hungry": p.Ellipse(48, 58, 14, 26, H("#d6a93a"), 0.2f, 1.2f); p.Line(new Vector2(48, 30), new Vector2(48, 90), 3, H("#a07a20")); break;
                case "milk": p.RoundRect(34, 34, 28, 48, 6, H("#a9b4bb"), 0.25f, 1.6f); p.RoundRect(40, 82, 16, 10, 3, H("#8f9aa1")); break;
                case "preg": p.Circle(38, 66, 12, H("#d9576a"), 0.1f, 0f); p.Circle(58, 66, 12, H("#d9576a"), 0.1f, 0f); p.Polygon(new[] { new Vector2(27, 62), new Vector2(48, 36), new Vector2(69, 62) }, H("#d9576a"), 0f); break;
            }
        });

        // ------------------------------------------------------------------ Arayüz simgeleri
        public static Texture2D Icon(string kind) => Make("icon_" + kind, 96, 96, p =>
        {
            switch (kind)
            {
                case "money": p.Circle(48, 48, 36, H("#e0b445"), 0.3f, 2.4f); p.Circle(48, 48, 24, H("#cf9f32"), -0.2f, 1.4f); break;
                case "energy": p.Polygon(new[] { new Vector2(54, 90), new Vector2(22, 44), new Vector2(46, 44), new Vector2(38, 6), new Vector2(74, 56), new Vector2(50, 56) }, H("#e8b730"), 0.3f); break;
                case "feed": p.RoundRect(22, 8, 52, 70, 16, H("#cdb07a"), 0.25f, 2f); p.Ellipse(48, 78, 22, 8, H("#b39560")); p.Line(new Vector2(36, 80), new Vector2(60, 80), 4, H("#8a6f43")); break;
                case "morale": p.Circle(34, 56, 20, H("#d9576a"), 0.2f, 1.8f); p.Circle(62, 56, 20, H("#d9576a"), 0.2f, 1.8f); p.Polygon(new[] { new Vector2(15, 50), new Vector2(48, 12), new Vector2(81, 50) }, H("#d9576a"), 0.2f); break;
                case "milk": p.RoundRect(26, 8, 44, 64, 10, H("#b8c2c8"), 0.3f, 2f); p.RoundRect(36, 70, 24, 16, 4, H("#9aa4aa"), 0.2f, 1.6f); break;
                case "egg": p.Ellipse(48, 44, 26, 34, H("#e8d2b0"), 0.3f, 2f); break;
                case "clock": p.Circle(48, 48, 36, H("#f1ede4"), 0.2f, 2.4f); p.Line(new Vector2(48, 48), new Vector2(48, 74), 5, H("#3a3a3a")); p.Line(new Vector2(48, 48), new Vector2(66, 48), 5, H("#3a3a3a")); break;
            }
        });

        // ------------------------------------------------------------------ Zemin
        /// <summary>Çiftlik zemini: çimen, avlu toprağı, patikalar ve otlak. world: dünya boyutu (kare), origin: sol-alt köşe.</summary>
        public static Texture2D Ground(int size, float world, Vector2 origin, Func<Vector2, float> dirtMask, Func<Vector2, float> pastureMask, Texture2D grassTex, Texture2D dirtTex)
        {
            var p = new Paint(size, size);
            var grassA = H("#7f9a4a"); var grassB = H("#6c8a3f"); var dirtA = H("#b39468"); var dirtB = H("#9c7d55"); var pasture = H("#8daa4f");
            Color[] gpx = grassTex != null && grassTex.isReadable ? grassTex.GetPixels() : null;
            Color[] dpx = dirtTex != null && dirtTex.isReadable ? dirtTex.GetPixels() : null;
            float k = world / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var w = new Vector2(origin.x + x * k, origin.y + y * k);
                    float n = Mathf.PerlinNoise(w.x * 0.18f, w.y * 0.18f) * 0.65f + Mathf.PerlinNoise(w.x * 0.9f, w.y * 0.9f) * 0.35f;
                    Color g = gpx != null ? Sample(gpx, grassTex.width, grassTex.height, w * 0.25f) : Color.Lerp(grassA, grassB, n);
                    float pm = pastureMask(w);
                    if (pm > 0) g = Color.Lerp(g, gpx != null ? g * 1.08f : Color.Lerp(pasture, grassA, n), pm);
                    float dm = dirtMask(w);
                    if (dm > 0)
                    {
                        float edge = Mathf.Clamp01((dm - 0.35f + (n - 0.5f) * 0.5f) * 3f);
                        Color d = dpx != null ? Sample(dpx, dirtTex.width, dirtTex.height, w * 0.25f) : Color.Lerp(dirtA, dirtB, n);
                        g = Color.Lerp(g, d, edge);
                    }
                    float spot = Mathf.PerlinNoise(w.x * 2.7f + 13f, w.y * 2.7f + 7f);
                    if (spot > 0.72f && dm < 0.3f) g = Paint.Mul(g, 1.08f);
                    p.Px[y * size + x] = new Color(g.r, g.g, g.b, 1f);
                }
            p.Grain(0.025f, 77);
            return p.ToTexture("PH_ground", true, FilterMode.Trilinear, TextureWrapMode.Clamp);
        }

        static Color Sample(Color[] px, int w, int h, Vector2 uv)
        {
            float u = uv.x - Mathf.Floor(uv.x), v = uv.y - Mathf.Floor(uv.y);
            int x = Mathf.Clamp((int)(u * w), 0, w - 1), y = Mathf.Clamp((int)(v * h), 0, h - 1);
            return px[y * w + x];
        }
    }
}
