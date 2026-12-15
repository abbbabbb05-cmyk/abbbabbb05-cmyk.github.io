// ECHO SHIFT - İlk 5 bölümün adım adım rehberi.
// Hedefin üstünde yumuşak parlayan bir halka + zıplayan ok, üstte kısa bir yazı balonu.
// Oyuncu adımı yapınca balon küçük bir "ding" ile sonraki adıma geçer.
using System;
using System.Collections.Generic;
using EchoShift.Core;
using UnityEngine;

namespace EchoShift.Game
{
    public sealed class TutorialStep
    {
        public int Round = 1;             // hangi hayatta gösterilir
        public int R = -1, C = -1;        // hedef kare (-1 => buton)
        public bool EchoButton;           // hedef YANKI butonu
        public string Tr, En;
        public Func<EchoGame, bool> Done;
    }

    public static class TutorialData
    {
        static TutorialStep Tile(int round, int r, int c, string tr, string en, Func<EchoGame, bool> done)
        {
            return new TutorialStep { Round = round, R = r, C = c, Tr = tr, En = en, Done = done };
        }

        static bool At(EchoGame g, int r, int c) { var p = g.Sim.Player; return p.R == r && p.C == c; }
        static bool Dead(EchoGame g, int r, int c) { int i = g.Board.ObjectAt(r, c); return i >= 0 && !g.Board.Objects[i].Alive; }
        static bool Alive(EchoGame g, int r, int c) { int i = g.Board.ObjectAt(r, c); return i >= 0 && g.Board.Objects[i].Alive; }
        static bool Won(EchoGame g) { return g.State == GameState.Won; }

        public static List<TutorialStep> For(int level)
        {
            var s = new List<TutorialStep>();
            switch (level)
            {
                case 1:
                    s.Add(Tile(1, 3, 1, "Buraya dokun.\nTik oraya yürür.", "Tap here.\nTik walks there.", g => g.Sim.GoldenTaken));
                    s.Add(Tile(1, 1, 3, "Harika! Şimdi portala dokun.", "Great! Now tap the portal.", Won));
                    break;
                case 2:
                    s.Add(Tile(1, 5, 3, "Ağaca dokun:\nzamanını çal!", "Tap the tree:\nsteal its time!", g => Dead(g, 5, 3)));
                    s.Add(Tile(1, 3, 3, "Ağaç kurudu, yol açıldı.\nBunu da çal.", "It withered, the path opened.\nSteal this one too.", g => Dead(g, 3, 3)));
                    s.Add(Tile(1, 1, 3, "Çaldığın saniyeler\nGELECEK'te birikir. Portala!", "Stolen seconds go to\nFUTURE. To the portal!", Won));
                    break;
                case 3:
                    s.Add(Tile(1, 5, 3, "Çiçekten zaman çal.", "Steal time from the flower.", g => Dead(g, 5, 3)));
                    s.Add(Tile(1, 5, 1, "Plakaya bas.\nKapı açılır.", "Step on the plate.\nThe door opens.", g => At(g, 5, 1)));
                    s.Add(new TutorialStep { Round = 1, EchoButton = true, Tr = "YANKI'ya bas.\nBu hâlin plakada kalır.", En = "Tap ECHO.\nThis you stays on the plate.", Done = g => g.Echoes.Count >= 1 });
                    s.Add(Tile(2, 1, 3, "Geçmişin kapıyı tutuyor.\nPortala koş!", "Your past holds the door.\nRun to the portal!", Won));
                    break;
                case 4:
                    s.Add(Tile(1, 6, 3, "Ağacı çal:\nhem zaman hem yol.", "Steal the tree:\ntime AND a path.", g => Dead(g, 6, 3)));
                    s.Add(Tile(1, 5, 3, "Plakaya geç.", "Step on the plate.", g => At(g, 5, 3)));
                    s.Add(new TutorialStep { Round = 1, EchoButton = true, Tr = "YANKI'ya bas.", En = "Tap ECHO.", Done = g => g.Echoes.Count >= 1 });
                    s.Add(Tile(2, 1, 1, "Kapı açılınca çıkışa koş.\nGeçmişini bozma!", "When the door opens, run.\nDon't break your past!", Won));
                    break;
                case 5:
                    s.Add(Tile(1, 5, 1, "Çiçekten zaman al.", "Take time from a flower.", g => Dead(g, 5, 1)));
                    s.Add(Tile(1, 5, 5, "Diğerinden de al.", "Take the other one too.", g => Dead(g, 5, 5)));
                    s.Add(Tile(1, 3, 3, "Yıkık köprüye dokun:\n5 saniye ver, onar!", "Tap the broken bridge:\ngive 5 seconds to fix it!", g => Alive(g, 3, 3)));
                    s.Add(Tile(1, 1, 3, "Köprü sağlam. Geç!", "Bridge fixed. Cross!", Won));
                    break;
            }
            return s;
        }
    }

    public sealed class Tutorial
    {
        readonly List<TutorialStep> _steps;
        readonly BoardView _view;
        readonly Func<Vector3> _echoBtnPos;
        readonly Transform _root, _ring, _ring2, _arrow, _bubble;
        readonly SpriteRenderer _ringSr, _ring2Sr, _glowSr, _arrowSr, _bubbleBg;
        readonly TextMesh _text;
        int _index = -1;
        float _t;
        Vector3 _pos, _targetPos;
        float _alpha;
        readonly float _bubbleTopY, _bubbleBottomY, _boardMidY;

        public bool Active { get { return _index >= 0 && _index < _steps.Count; } }

        public Tutorial(int level, Transform parent, BoardView view, Func<Vector3> echoBtnPos,
                        float bubbleTopY, float bubbleBottomY, float boardMidY)
        {
            _bubbleTopY = bubbleTopY; _bubbleBottomY = bubbleBottomY; _boardMidY = boardMidY;
            float bubbleY = bubbleTopY;
            _steps = TutorialData.For(level);
            _view = view;
            _echoBtnPos = echoBtnPos;
            _root = new GameObject("Tutorial").transform;
            _root.SetParent(parent, false);

            var marker = new GameObject("Marker").transform;
            marker.SetParent(_root, false);
            _glowSr = Spr.Make("Glow", marker, "glow", Palette.WithA(Palette.Gold, 0.35f), 85, 1.6f);
            _ringSr = Spr.Make("Ring", marker, "ringthin", Palette.Gold, 86, 1.05f);
            _ring2Sr = Spr.Make("Ring2", marker, "ringthin", Palette.Gold, 86, 1.05f);
            _ring = _ringSr.transform; _ring2 = _ring2Sr.transform;
            _arrowSr = Spr.Make("Arrow", marker, "triangle", Palette.Gold, 87, 0.42f);
            _arrow = _arrowSr.transform;
            _arrow.localRotation = Quaternion.Euler(0, 0, 180f); // aşağı bakan ok

            _bubble = new GameObject("Bubble").transform;
            _bubble.SetParent(_root, false);
            _bubble.localPosition = new Vector3(0f, bubbleY, 0f);
            _bubbleBg = Spr.Make("Bg", _bubble, "rounded", Palette.WithA(Palette.Hex(0xFFF6E0), 0.96f), 88, 1f);
            _bubbleBg.transform.localScale = new Vector3(6.4f, 1.35f, 1f);
            _text = Ui.Label(_bubble, "", 0.34f, Palette.Hex(0x1A1440), 89);
            _root.gameObject.SetActive(false);
        }

        /// <summary>Hayat başladığında (veya geri sarıldığında) o hayatın ilk adımına dön.</summary>
        public void OnRoundStart(int round)
        {
            int idx = -1;
            for (int i = 0; i < _steps.Count; i++) if (_steps[i].Round == round) { idx = i; break; }
            if (idx < 0)
            {
                // bu hayat için adım yoksa, en son adımı göster (genelde "portala koş")
                for (int i = _steps.Count - 1; i >= 0; i--) if (_steps[i].Round <= round) { idx = i; break; }
            }
            Show(idx, false);
        }

        void Show(int idx, bool ding)
        {
            _index = idx;
            if (!Active) { _root.gameObject.SetActive(false); return; }
            _root.gameObject.SetActive(true);
            var st = _steps[idx];
            _text.text = Loc.Tr ? st.Tr : st.En;
            _targetPos = Target(st);
            if (_alpha <= 0.01f) _pos = _targetPos;
            _t = 0f;
            // balon esneyerek gelir
            var b = _bubble;
            Tween.Kill(b);
            Tween.Run(b, 0.35f, Ease.OutBack, k => { if (b != null) b.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, k); });
            if (ding) { AudioManager.I.Play("star", 0.5f, 1.25f); Haptics.Light(); }
        }

        Vector3 Target(TutorialStep st)
        {
            if (st.EchoButton) return _echoBtnPos() - _root.parent.position;
            return _view.TilePos(st.R, st.C) + (_view.Root.localPosition);
        }

        public void Update(EchoGame game, float dt, bool blocked)
        {
            if (!Active) return;
            var st = _steps[_index];
            if (st.Round <= game.Round && st.Done(game))
            {
                Show(_index + 1, true);
                if (!Active) return;
                st = _steps[_index];
            }
            _t += dt;
            _targetPos = Target(st);
            _pos = Vector3.Lerp(_pos, _targetPos, 1f - Mathf.Exp(-dt * 8f));
            bool show = !blocked && st.Round <= game.Round;
            _alpha = Mathf.MoveTowards(_alpha, show ? 1f : 0f, dt * 4f);

            var marker = _ring.parent;
            marker.localPosition = _pos;
            // balon hedefi asla kapatmasın: hedef üst yarıdaysa balon aşağıda, değilse yukarıda
            float by = (!st.EchoButton && _targetPos.y > _boardMidY) ? _bubbleBottomY : _bubbleTopY;
            var bp = _bubble.localPosition;
            bp.y = Mathf.Lerp(bp.y, by, 1f - Mathf.Exp(-dt * 10f));
            _bubble.localPosition = bp;
            // yumuşak nefes alan halka + dışa yayılan ikinci halka
            float breathe = 1f + 0.08f * Mathf.Sin(_t * 4f);
            float sizeK = st.EchoButton ? 2.4f : 1f;
            _ring.localScale = Vector3.one * 1.05f * breathe * sizeK;
            float wave = (_t * 0.9f) % 1f;
            _ring2.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.8f, wave) * sizeK;
            _ring2Sr.color = Palette.WithA(Palette.Gold, (1f - wave) * 0.7f * _alpha);
            _ringSr.color = Palette.WithA(Palette.Gold, 0.9f * _alpha);
            _glowSr.color = Palette.WithA(Palette.Gold, (0.25f + 0.1f * Mathf.Sin(_t * 4f)) * _alpha);
            _glowSr.transform.localScale = Vector3.one * 1.6f * sizeK;
            float bob = Mathf.Abs(Mathf.Sin(_t * 3.5f)) * 0.22f;
            _arrow.localPosition = new Vector3(0f, (st.EchoButton ? 1.25f : 0.85f) + bob, 0f);
            _arrowSr.color = Palette.WithA(Palette.Gold, _alpha);
            _bubbleBg.color = Palette.WithA(Palette.Hex(0xFFF6E0), 0.96f * _alpha);
            _text.color = Palette.WithA(Palette.Hex(0x1A1440), _alpha);
        }

        public void Destroy() { if (_root != null) UnityEngine.Object.Destroy(_root.gameObject); }
    }
}
