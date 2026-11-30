// Yeni oyuncu rehberi: oyun durumuna bakarak sıradaki mantıklı adımı seçer,
// hedef binanın üstünde zıplayan bir ok gösterir ve alt şeritte ne yapılacağını yazar.
// İlk 3 hedef tamamlanınca ya da ayarlardan kapatılınca kendiliğinden kaybolur.
using DededenKalma.Core;
using UnityEngine;

namespace DededenKalma
{
    public struct GuideStep
    {
        public string Key;
        public string[] Args;
        public Spot? Target;
    }

    public static class Guide
    {
        const string PrefKey = "dk.guide";
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
            set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>
        /// Oklu rehber ilk 4 gün çalışır; ilk inek alınmadıysa ilk inek alınana kadar (en çok 40. güne dek) devam eder.
        /// Sonrasında iş işaretleri ve öğretici kartlar yol gösterir.
        /// </summary>
        public static bool Finished(GameState s) => s.day > 40 || (s.day > 4 && s.animals.Exists(a => a.Sp == Species.Cow));
        public static bool Active(GameState s) => Enabled && !Finished(s) && !s.gameOver;

        /// <summary>Şu anki önerilen adım (yoksa Key null).</summary>
        public static GuideStep Next(Simulation sim)
        {
            var s = sim.S;
            var none = new GuideStep();
            if (!Active(s)) return none;
            var t = s.today;
            var yerli = Defs.Breed("cow.yerli");
            int cowCost = sim.BuyPrice(yerli, false) + sim.TransportFee(Species.Cow);

            if (sim.Count(Species.Cow) == 0)
            {
                if (t.market && s.money >= cowCost) return Step("guide.buycow", null);
                if (sim.MarketDay && !t.market && s.money >= cowCost && s.energy >= sim.MarketEnergy) return Step("guide.market", Spot.Road);
                if (!t.worked && t.jobAvailable && s.energy >= Defs.DayJobEnergy) return Step("guide.dayjob", Spot.Road, Loc.M(Defs.DayJobPay));
                if (s.money < cowCost) return Step("guide.save", Spot.House, Loc.M(cowCost - s.money), Loc.N(Calendar.NextMarketIn(sim.Today.Weekday)));
                return Step("guide.sleep", Spot.House);
            }

            if (s.feed < sim.FeedNeedToday() * 2f && s.money > 300) return Step("guide.feed.buy", Spot.Shed);
            if (!t.grazed && sim.GrazingOpen && sim.TaskBlocker(FarmTask.Graze) == null) return Step("guide.graze", Spot.Pasture);
            if (!t.fed && sim.TaskBlocker(FarmTask.Feed) == null) return Step("guide.fed", Spot.Barn);
            if (!t.milked && sim.TaskBlocker(FarmTask.Milk) == null) return Step("guide.milk", Spot.Barn);
            if (s.hygBarn < 50 && sim.TaskBlocker(FarmTask.CleanBarn) == null) return Step("guide.clean", Spot.Barn);
            if (sim.Count(Species.Chicken) == 0 && s.money > 6000) return Step("guide.chickens", Spot.Road);
            if (!t.worked && t.jobAvailable && sim.TaskBlocker(FarmTask.DayJob) == null) return Step("guide.dayjob", Spot.Road, Loc.M(Defs.DayJobPay));
            return Step("guide.sleep", Spot.House);
        }

        static GuideStep Step(string key, Spot? target, params string[] args) => new GuideStep { Key = key, Target = target, Args = args };
    }

    /// <summary>Hedefin üstünde zıplayan ok.</summary>
    public sealed class GuideArrow : MonoBehaviour
    {
        MeshRenderer _r;
        Vector3 _base;
        float _t;
        static Texture2D _tex;

        /// <summary>Hedef dünya konumu (ekran kenarı oku için); ok gizliyse null.</summary>
        public Vector3? Target { get; private set; }

        public static Texture2D ArrowTexture()
        {
            if (_tex != null) return _tex;
            var p = new Paint(128, 160);
            var c = new Color(1f, 0.8f, 0.22f);
            var shadow = new Color(0.35f, 0.22f, 0.05f, 0.9f);
            var pts = new[] { new Vector2(64, 4), new Vector2(120, 72), new Vector2(86, 72), new Vector2(86, 156), new Vector2(42, 156), new Vector2(42, 72), new Vector2(8, 72) };
            var inner = new[] { new Vector2(64, 16), new Vector2(108, 68), new Vector2(80, 68), new Vector2(80, 150), new Vector2(48, 150), new Vector2(48, 68), new Vector2(20, 68) };
            p.Polygon(pts, shadow, 0f);
            p.Polygon(inner, c, 0.35f);
            _tex = p.ToTexture("PH_arrow");
            return _tex;
        }

        public void Init()
        {
            _r = Art.Billboard("RehberOku", ArrowTexture(), transform, Vector3.zero, 1.2f, 0f, false);
            _r.sharedMaterial.SetFloat(Art.Emission, 0.45f);
            _r.gameObject.SetActive(false);
        }

        public void Show(Interactable target)
        {
            if (target == null) { _r.gameObject.SetActive(false); Target = null; return; }
            float h = target.Renderer != null ? target.Renderer.bounds.max.y : 3f;
            _base = target.transform.position + new Vector3(0f, h + 2.1f, 0f); // iş işaretinin üstünde
            Target = _base;
            _r.gameObject.SetActive(true);
        }

        void Update()
        {
            if (!_r.gameObject.activeSelf) return;
            _t += Time.deltaTime;
            _r.transform.position = _base + new Vector3(0f, Mathf.Abs(Mathf.Sin(_t * 3.2f)) * 0.6f, 0f);
        }
    }
}
