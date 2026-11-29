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

        public static bool Finished(GameState s) => s.goals.Count >= 3 || s.day > 60;

        /// <summary>Şu anki önerilen adım (yoksa Key null).</summary>
        public static GuideStep Next(Simulation sim)
        {
            var s = sim.S;
            var none = new GuideStep();
            if (!Enabled || s.gameOver || Finished(s)) return none;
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

        public void Init()
        {
            var p = new Paint(128, 160);
            var c = new Color(1f, 0.82f, 0.25f);
            p.Polygon(new[] { new Vector2(64, 4), new Vector2(118, 70), new Vector2(84, 70), new Vector2(84, 154), new Vector2(44, 154), new Vector2(44, 70), new Vector2(10, 70) }, c, 0.3f);
            var tex = p.ToTexture("PH_arrow");
            _r = Art.Billboard("RehberOku", tex, transform, Vector3.zero, 1.1f, 0f, false);
            _r.sharedMaterial.SetFloat(Art.Emission, 0.35f);
            _r.gameObject.SetActive(false);
        }

        public void Show(Interactable target)
        {
            if (target == null) { _r.gameObject.SetActive(false); return; }
            float h = target.Renderer != null ? target.Renderer.bounds.max.y : 3f;
            _base = target.transform.position + new Vector3(0f, h + 0.6f, 0f);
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
