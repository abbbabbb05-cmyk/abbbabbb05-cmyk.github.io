// Dokunmatik + fare girişi tek yerde: dokunma (tap), sürükleme (pan), sıkıştırma ve tekerlek (zoom).
// Input System paketi varsa onu, yoksa eski Input Manager'ı kullanır. Arayüzün üstünde başlayan hareketler yok sayılır.
using System;
using System.Collections.Generic;
using UnityEngine;
#if DK_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DededenKalma
{
    public sealed class PointerInput
    {
        public event Action<Vector2> Tap;
        public event Action<Vector2> Drag;   // piksel delta
        public event Action<float> Zoom;     // çarpan (<1 yakınlaş)

        public Func<Vector2, bool> IsOverUI;
        public bool Enabled = true;

        struct Ptr { public int Id; public Vector2 Pos; }
        readonly List<Ptr> _ptrs = new List<Ptr>(4);
        readonly List<Ptr> _prev = new List<Ptr>(4);
        bool _gestureActive, _gestureBlocked, _dragging, _multi;
        Vector2 _startPos;
        float _startTime;
        float _pinchPrev;

        float DragThreshold => Mathf.Max(10f, Screen.dpi > 0 ? Screen.dpi * 0.09f : 12f);

        public void Update()
        {
            _prev.Clear();
            _prev.AddRange(_ptrs);
            _ptrs.Clear();
            float wheel = 0f;
            Read(_ptrs, ref wheel);

            if (!Enabled) { _gestureActive = false; return; }

            if (Mathf.Abs(wheel) > 0.01f && !(IsOverUI != null && IsOverUI(MousePos())))
                Zoom?.Invoke(wheel > 0 ? 0.9f : 1.11f);

            if (_ptrs.Count == 0)
            {
                if (_gestureActive && !_gestureBlocked && !_dragging && !_multi && Time.unscaledTime - _startTime < 0.6f && _prev.Count == 1)
                    Tap?.Invoke(_prev[0].Pos);
                _gestureActive = false; _dragging = false; _multi = false; _gestureBlocked = false;
                return;
            }

            if (!_gestureActive)
            {
                _gestureActive = true;
                _startPos = _ptrs[0].Pos;
                _startTime = Time.unscaledTime;
                _gestureBlocked = IsOverUI != null && IsOverUI(_startPos);
                _dragging = false; _multi = false;
                _pinchPrev = 0f;
            }
            if (_gestureBlocked) return;

            if (_ptrs.Count >= 2)
            {
                _multi = true;
                float d = Vector2.Distance(_ptrs[0].Pos, _ptrs[1].Pos);
                if (_pinchPrev > 1f && d > 1f) Zoom?.Invoke(_pinchPrev / d);
                _pinchPrev = d;
                return;
            }
            _pinchPrev = 0f;

            var p = _ptrs[0];
            if (!_dragging && (p.Pos - _startPos).magnitude > DragThreshold) _dragging = true;
            if (_dragging)
            {
                for (int i = 0; i < _prev.Count; i++)
                    if (_prev[i].Id == p.Id) { var delta = p.Pos - _prev[i].Pos; if (delta.sqrMagnitude > 0f) Drag?.Invoke(delta); break; }
            }
        }

#if DK_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        static void Read(List<Ptr> list, ref float wheel)
        {
            var ts = Touchscreen.current;
            if (ts != null)
            {
                var touches = ts.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    var t = touches[i];
                    if (t.press.isPressed) list.Add(new Ptr { Id = t.touchId.ReadValue(), Pos = t.position.ReadValue() });
                }
                if (list.Count > 0) return;
            }
            var m = Mouse.current;
            if (m != null)
            {
                if (m.leftButton.isPressed || m.rightButton.isPressed) list.Add(new Ptr { Id = -1, Pos = m.position.ReadValue() });
                wheel = m.scroll.ReadValue().y;
            }
        }

        static Vector2 MousePos() { var m = Mouse.current; return m != null ? m.position.ReadValue() : Vector2.zero; }
#else
        static void Read(List<Ptr> list, ref float wheel)
        {
            int n = Input.touchCount;
            if (n > 0)
            {
                for (int i = 0; i < n; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) list.Add(new Ptr { Id = t.fingerId, Pos = t.position });
                }
                return;
            }
            if (Input.GetMouseButton(0) || Input.GetMouseButton(1)) list.Add(new Ptr { Id = -1, Pos = Input.mousePosition });
            wheel = Input.mouseScrollDelta.y;
        }

        static Vector2 MousePos() => Input.mousePosition;
#endif
    }
}
