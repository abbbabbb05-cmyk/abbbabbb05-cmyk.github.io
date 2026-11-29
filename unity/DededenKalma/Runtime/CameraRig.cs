// Sabit açılı 2.5D kamera: sürükleyerek kaydırma, iki parmakla/tekerlekle yakınlaştırma, oyuncuyu takip.
using UnityEngine;

namespace DededenKalma
{
    public sealed class CameraRig : MonoBehaviour
    {
        public const float Pitch = 50f;
        public Camera Cam { get; private set; }
        Vector3 _focus, _focusTarget;
        float _dist = 22f, _distTarget = 22f;
        public float MinDist = 11f, MaxDist = 42f;
        Transform _follow;
        float _followHold;   // elle kaydırıldıktan sonra takibi bir süre bırak
        Vector3 _vel;

        public void Init(Camera cam, Vector3 focus)
        {
            Cam = cam;
            cam.orthographic = false;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 220f;
            Art.BillboardRotation = Quaternion.Euler(Pitch, 0f, 0f);
            _focus = _focusTarget = focus;
            Apply();
        }

        public void Follow(Transform t) { _follow = t; }

        public void Pan(Vector2 screenDelta)
        {
            if (Cam == null) return;
            // Ekran pikselini yer düzlemindeki dünya birimine çevir (odak mesafesine göre).
            float worldPerPixel = 2f * _dist * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
            var d = new Vector3(-screenDelta.x * worldPerPixel, 0f, -screenDelta.y * worldPerPixel / Mathf.Sin(Pitch * Mathf.Deg2Rad));
            _focusTarget += d;
            _focus += d;
            ClampFocus();
            _followHold = 4f;
        }

        public void Zoom(float factor)
        {
            _distTarget = Mathf.Clamp(_distTarget * factor, MinDist, MaxDist);
        }

        public void FocusOn(Vector3 p) { _focusTarget = p; _followHold = 0f; ClampFocus(); }

        void ClampFocus()
        {
            var b = FarmLayout.CameraBounds;
            _focusTarget.x = Mathf.Clamp(_focusTarget.x, b.xMin, b.xMax);
            _focusTarget.z = Mathf.Clamp(_focusTarget.z, b.yMin, b.yMax);
            _focus.x = Mathf.Clamp(_focus.x, b.xMin, b.xMax);
            _focus.z = Mathf.Clamp(_focus.z, b.yMin, b.yMax);
        }

        public void Tick(float dt)
        {
            if (_followHold > 0f) _followHold -= dt;
            else if (_follow != null)
            {
                _focusTarget = _follow.position;
                ClampFocus();
            }
            _focus = Vector3.SmoothDamp(_focus, _focusTarget, ref _vel, 0.35f, 60f, dt);
            _dist = Mathf.Lerp(_dist, _distTarget, 1f - Mathf.Exp(-dt * 8f));
            Apply();
        }

        void Apply()
        {
            if (Cam == null) return;
            var rot = Quaternion.Euler(Pitch, 0f, 0f);
            Cam.transform.rotation = rot;
            Cam.transform.position = _focus + Vector3.up * 0.8f - rot * Vector3.forward * _dist;
        }

        /// <summary>Ekran noktasından yer düzlemine (y=0) ışın.</summary>
        public bool GroundPoint(Vector2 screen, out Vector3 world)
        {
            world = Vector3.zero;
            if (Cam == null) return false;
            var ray = Cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, Vector3.zero);
            float d;
            if (!plane.Raycast(ray, out d)) return false;
            world = ray.GetPoint(d);
            return true;
        }
    }
}
