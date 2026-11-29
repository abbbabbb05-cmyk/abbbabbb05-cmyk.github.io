// Kukla animasyonu: parçalar kod ile oynatılır (nefes, yürüme, otlama, kuyruk/kulak, iş yapma).
// Performans: her kukla kendi Update'ini çalıştırmaz; HerdView / PlayerAvatar tek döngüde Tick çağırır.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DededenKalma
{
    public enum Pose { Idle, Walk, Graze, Work, Sleep }

    public sealed class Puppet : MonoBehaviour
    {
        public RigDef Def { get; private set; }
        Transform _flip;
        Transform[] _parts;
        string[] _roles;
        Vector3[] _basePos;
        Vector3[] _baseScale;
        MeshRenderer[] _renderers;
        float _t, _walkPhase, _poseW, _grazeW, _workW, _sleepW;
        float _earTimer, _earFlick, _tailFlick, _flapTimer, _flap, _lookTimer, _look;
        bool _facingRight = true;
        float _flipCur = 1f;
        float _seed;
        MaterialPropertyBlock _mpb;
        float _flash;

        public Pose Pose = Pose.Idle;
        public float Speed;          // dünya birimi/sn (yürüme ritmi için)
        public float StrideLength = 1.2f;

        public static Puppet Create(RigDef def, Transform parent, string name, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Puppet>();
            p.Build(def, scale);
            return p;
        }

        void Build(RigDef def, float scale)
        {
            Def = def;
            _seed = Random.value * 100f;
            transform.rotation = Art.BillboardRotation;
            _flip = new GameObject("flip").transform;
            _flip.SetParent(transform, false);
            _flip.localScale = new Vector3(scale, scale, 1f);

            int n = def.parts.Count;
            _parts = new Transform[n];
            _roles = new string[n];
            _basePos = new Vector3[n];
            _baseScale = new Vector3[n];
            _renderers = new MeshRenderer[n];
            var byName = new Dictionary<string, int>();
            for (int i = 0; i < n; i++) byName[def.parts[i].name] = i;
            var mat = Art.MaterialFor(def.Tex);

            for (int i = 0; i < n; i++)
            {
                var part = def.parts[i];
                var go = new GameObject(part.name);
                _parts[i] = go.transform;
                _roles[i] = part.role ?? "";
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = def.Meshes[i];
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                _renderers[i] = mr;
            }
            // Hiyerarşi ve konumlar (ebeveynden sonra kur)
            for (int i = 0; i < n; i++)
            {
                var part = def.parts[i];
                int pi;
                bool hasParent = !string.IsNullOrEmpty(part.parent) && byName.TryGetValue(part.parent, out pi) && pi != i;
                Transform parentT = hasParent ? _parts[byName[part.parent]] : _flip;
                _parts[i].SetParent(parentT, false);
                // Z: büyük sıra kameraya daha yakın. Yerel -Z kameraya doğrudur.
                float parentOrder = hasParent ? def.parts[byName[part.parent]].order : 0;
                float dz = -(part.order - parentOrder) * 0.004f;
                _parts[i].localPosition = new Vector3(part.ox / def.ppu, part.oy / def.ppu, dz);
                _basePos[i] = _parts[i].localPosition;
                _baseScale[i] = Vector3.one;
            }
        }

        public void SetFacing(bool right) { _facingRight = right; }
        public bool FacingRight => _facingRight;

        public void SetHighlight(float v)
        {
            if (Mathf.Approximately(v, _flash)) return;
            _flash = v;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (v <= 0f) { _renderers[i].SetPropertyBlock(null); continue; }
                _renderers[i].GetPropertyBlock(_mpb);
                _mpb.SetFloat(Art.Flash, v);
                _renderers[i].SetPropertyBlock(_mpb);
            }
        }

        public void SetVisible(bool v)
        {
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].enabled = v;
        }

        /// <summary>Animasyonu ilerletir. HerdView/PlayerAvatar her karede çağırır.</summary>
        public void Tick(float dt)
        {
            _t += dt;
            float target = _facingRight ? 1f : -1f;
            _flipCur = Mathf.MoveTowards(_flipCur, target, dt * 9f);
            float mag = Mathf.Abs(_flip.localScale.y);
            float fx = Mathf.Abs(_flipCur) < 0.08f ? 0.08f * target : _flipCur; // sıfır ölçek bozuk matris üretir
            _flip.localScale = new Vector3(mag * fx, mag, 1f);

            float walking = Pose == Pose.Walk ? Mathf.Clamp01(Speed / 0.6f) : 0f;
            _poseW = Mathf.MoveTowards(_poseW, walking, dt * 5f);
            _grazeW = Mathf.MoveTowards(_grazeW, Pose == Pose.Graze ? 1f : 0f, dt * 2.2f);
            _workW = Mathf.MoveTowards(_workW, Pose == Pose.Work ? 1f : 0f, dt * 4f);
            _sleepW = Mathf.MoveTowards(_sleepW, Pose == Pose.Sleep ? 1f : 0f, dt * 1.5f);
            if (Speed > 0.01f) _walkPhase += dt * Speed / Mathf.Max(0.2f, StrideLength) * Mathf.PI * 2f;

            // Rastgele kulak, kuyruk, kanat ve bakış hareketleri
            _earTimer -= dt;
            if (_earTimer <= 0) { _earTimer = Random.Range(2.5f, 7f); _earFlick = 1f; }
            _earFlick = Mathf.MoveTowards(_earFlick, 0f, dt * 4f);
            if (Random.value < dt * 0.15f) _tailFlick = 1f;
            _tailFlick = Mathf.MoveTowards(_tailFlick, 0f, dt * 2.5f);
            _flapTimer -= dt;
            if (_flapTimer <= 0) { _flapTimer = Random.Range(5f, 14f); _flap = 1f; }
            _flap = Mathf.MoveTowards(_flap, 0f, dt * 2f);
            _lookTimer -= dt;
            if (_lookTimer <= 0) { _lookTimer = Random.Range(2f, 6f); _look = Random.Range(-1f, 1f); }

            float breathe = Mathf.Sin(_t * 2.1f + _seed) * 0.012f;
            float sw = Mathf.Sin(_walkPhase);
            float sw2 = Mathf.Sin(_walkPhase + Mathf.PI);
            float bob = Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.035f * _poseW;
            float legAmp = 26f * _poseW;

            for (int i = 0; i < _parts.Length; i++)
            {
                var tr = _parts[i];
                var bp = _basePos[i];
                float rot = 0f;
                Vector3 pos = bp;
                Vector3 scl = _baseScale[i];
                switch (_roles[i])
                {
                    case "body":
                        pos.y += bob - _sleepW * 0.25f;
                        scl = new Vector3(1f - breathe * 0.4f, 1f + breathe, 1f);
                        rot = _workW * -18f + Mathf.Sin(_walkPhase * 2f) * 1.2f * _poseW;
                        break;
                    case "body_single":
                        // Tek parça görsel: nefes, adım sallantısı, otlarken öne eğilme
                        pos.y += bob;
                        scl = new Vector3(1f - breathe * 0.5f + Mathf.Sin(_walkPhase * 2f) * 0.02f * _poseW, 1f + breathe * 1.2f, 1f);
                        rot = Mathf.Sin(_walkPhase) * 2.5f * _poseW - _grazeW * 4f + _workW * -8f;
                        break;
                    case "head":
                        rot = Mathf.Sin(_t * 0.7f + _seed) * 3f + _look * 6f * (1 - _grazeW) - _grazeW * (32f + Mathf.Sin(_t * 3f) * 4f)
                              + Mathf.Sin(_walkPhase * 2f) * 4f * _poseW - _workW * 12f - _sleepW * 20f;
                        break;
                    case "neck":
                        rot = Mathf.Sin(_t * 0.9f + _seed) * 5f + _look * 8f - _grazeW * 55f + Mathf.Sin(_walkPhase * 2f) * 8f * _poseW;
                        break;
                    case "tail":
                        rot = Mathf.Sin(_t * 2.6f + _seed) * 9f + _tailFlick * Mathf.Sin(_t * 18f) * 20f + sw * 6f * _poseW;
                        break;
                    case "ear":
                        rot = Mathf.Sin(_t * 1.3f + _seed) * 4f + _earFlick * Mathf.Sin(_earFlick * 14f) * 22f;
                        break;
                    case "wing":
                        rot = _flap * Mathf.Sin(_t * 26f) * 24f + Mathf.Sin(_walkPhase) * 6f * _poseW;
                        break;
                    case "leg_fn": case "leg_bf": case "leg_n":
                        rot = sw * legAmp;
                        break;
                    case "leg_ff": case "leg_bn": case "leg_f":
                        rot = sw2 * legAmp;
                        break;
                    case "arm_n":
                        rot = sw2 * legAmp * 0.9f + _workW * (60f + Mathf.Sin(_t * 7f) * 22f) + Mathf.Sin(_t * 1.1f + _seed) * 2f;
                        break;
                    case "arm_f":
                        rot = sw * legAmp * 0.9f + _workW * (55f + Mathf.Sin(_t * 7f + 1.4f) * 22f) + Mathf.Sin(_t * 1.1f + _seed + 1f) * 2f;
                        break;
                }
                tr.localPosition = pos;
                tr.localRotation = Quaternion.Euler(0f, 0f, rot);
                tr.localScale = scl;
            }
        }
    }
}
