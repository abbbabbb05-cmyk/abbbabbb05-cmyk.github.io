using System; using System.IO; using System.Text; using DededenKalma; using DededenKalma.Core; using UnityEngine;
static class Program
{
    static void Ppm(Texture2D t, string path)
    {   // PAM (RGBA) — Python ile PNG'ye çevrilir
        using var f = File.Create(path);
        var head = Encoding.ASCII.GetBytes($"P7\nWIDTH {t.width}\nHEIGHT {t.height}\nDEPTH 4\nMAXVAL 255\nTUPLTYPE RGB_ALPHA\nENDHDR\n");
        f.Write(head);
        for (int y = t.height - 1; y >= 0; y--) for (int x = 0; x < t.width; x++) { var c = t.px[y * t.width + x]; f.WriteByte(B(c.r)); f.WriteByte(B(c.g)); f.WriteByte(B(c.b)); f.WriteByte(B(c.a)); }
    }
    static byte B(float v) => (byte)Math.Round(Mathf.Clamp01(v) * 255);
    static void Main(string[] a)
    {
        var dir = a.Length > 0 ? a[0] : "out"; Directory.CreateDirectory(dir);
        var sb = new StringBuilder("{");
        foreach (var b in Defs.Breeds) { var r = Placeholders.AnimalRig(b.Id); Ppm(r.Tex, $"{dir}/rig_{b.Id}.pam"); sb.Append($"\"{b.Id}\":{Json(r)},"); }
        foreach (var h in new[] { "baba", "zeynep", "elif", "ali" }) { var r = Placeholders.HumanRig(h); Ppm(r.Tex, $"{dir}/rig_human.{h}.pam"); sb.Append($"\"human.{h}\":{Json(r)},"); }
        sb.Length--; sb.Append("}"); File.WriteAllText($"{dir}/rigs.json", sb.ToString());
        Ppm(Placeholders.House(), $"{dir}/b_house.pam"); for (int i = 0; i < 4; i++) Ppm(Placeholders.Barn(i), $"{dir}/b_barn{i}.pam"); for (int i = 0; i < 3; i++) Ppm(Placeholders.Coop(i), $"{dir}/b_coop{i}.pam");
        Ppm(Placeholders.Shed(), $"{dir}/b_shed.pam"); Ppm(Placeholders.DogHouse(), $"{dir}/b_doghouse.pam"); Ppm(Placeholders.Poplar(), $"{dir}/p_poplar.pam"); Ppm(Placeholders.Walnut(), $"{dir}/p_walnut.pam");
        Ppm(Placeholders.Fence(), $"{dir}/p_fence.pam"); Ppm(Placeholders.Haystack(), $"{dir}/p_hay.pam"); Ppm(Placeholders.Trough(), $"{dir}/p_trough.pam"); Ppm(Placeholders.MilkCans(), $"{dir}/p_cans.pam");
        Ppm(Placeholders.Bush(), $"{dir}/p_bush.pam"); Ppm(Placeholders.Sign(), $"{dir}/p_sign.pam"); Ppm(Placeholders.Well(), $"{dir}/p_well.pam"); Ppm(Placeholders.Tractor(), $"{dir}/p_tractor.pam"); Ppm(Placeholders.Pickup(), $"{dir}/p_pickup.pam"); Ppm(Placeholders.Moto(), $"{dir}/p_moto.pam");
        foreach (var k in new[] { "sick", "hungry", "milk", "preg" }) Ppm(Placeholders.Bubble(k), $"{dir}/u_bubble_{k}.pam");
        foreach (var k in new[] { "money", "energy", "feed", "morale", "milk", "egg", "clock" }) Ppm(Placeholders.Icon(k), $"{dir}/u_icon_{k}.pam");
        Ppm(Placeholders.Ground(640, FarmLayout.GroundSize, FarmLayout.GroundOrigin, p => Mathf.Max(FarmLayout.DirtMask(p), FarmLayout.FieldMask(p) * 0.9f), FarmLayout.PastureMask, null, null), $"{dir}/g_ground.pam");
        Console.WriteLine("ok");
    }
    static string Json(RigDef r)
    {
        var sb = new StringBuilder($"{{\"ppu\":{r.ppu},\"parts\":[");
        foreach (var p in r.parts) sb.Append($"{{\"name\":\"{p.name}\",\"parent\":\"{p.parent}\",\"role\":\"{p.role}\",\"x\":{p.x},\"y\":{p.y},\"w\":{p.w},\"h\":{p.h},\"px\":{p.px},\"py\":{p.py},\"ox\":{p.ox},\"oy\":{p.oy},\"order\":{p.order}}},");
        if (r.parts.Count > 0) sb.Length--; sb.Append("]}"); return sb.ToString();
    }
}
