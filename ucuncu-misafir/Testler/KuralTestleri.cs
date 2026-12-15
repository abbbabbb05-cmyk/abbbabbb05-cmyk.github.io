using System; using System.Collections.Generic; using System.Linq;
static class P {
  static int hata = 0;
  static void Check(bool c, string m){ if(!c){ hata++; if(hata<30) Console.WriteLine("HATA: "+m);} }
  static MisafirKural Yeni(Random r, int night){ var k=new MisafirKural(n=>r.Next(n)); k.unlock=3; k.night=night; k.page=MisafirKural.Brifing; return k; }
  static void Degismez(MisafirKural k){
    Check(k.panic>=0, "panik negatif"); Check(k.score>=0,"puan negatif");
    Check(k.page>=0&&k.page<=6,"gecersiz sayfa"); Check(k.cam>=0&&k.cam<4,"gecersiz kamera");
    Check(k.room>=0&&k.room<=3,"gecersiz oda"); Check(k.miss>=0&&k.miss<=2,"ihlal sayisi "+k.miss);
    if(k.ghost>=0){ Check(k.ghost!=k.room,"hayalet ziyaretci odasinda"); Check(k.page==MisafirKural.Oyun||k.page==MisafirKural.Duraklat,"hayalet oyun disinda"); }
    Check(k.chain>=0&&k.chain<=5,"seri"); foreach(var s in k.Sesler) Check(s>=0&&s<MisafirKural.SesSayisi && s!=0 && s!=12 && s!=13,"gecersiz tek seferlik ses "+s);
    Check(k.events<=k.night,"olay sayisi fazla");
  }
  // Ses eşleşme testleri: her eylemin tam olarak beklenen sesi üretmesi
  static void SesTestleri(){
    var r=new Random(1); var k=Yeni(r,1); k.Begin();
    Check(k.Sesler.SequenceEqual(new[]{MisafirKural.SesStatik}),"Begin sesi");
    k.Sesler.Clear();
    // geçiş sırasında efekt engelli
    Check(!k.Effect(0),"gecis sirasinda efekt calisti"); Check(k.Sesler.Count==0,"engelli efekt ses cikardi");
    for(int i=0;i<60;i++) k.Tick(1/60f);
    for(int e=0;e<4;e++){ k.Sesler.Clear(); k.cd=0; k.fx=0; bool ok=k.Effect(e); Check(ok,"efekt "+e+" calismadi"); Check(k.Sesler.Count>=1 && k.Sesler[0]==MisafirKural.SesKapi+e, "efekt "+e+" yanlis ses "+string.Join(",",k.Sesler)); k.panic=10; }
    // bekleme süresinde ikinci efekt ses çıkarmaz
    k.Sesler.Clear(); Check(!k.Effect(1) && k.Sesler.Count==0,"beklemede efekt");
    // hayalet: kısa zil (canlı)
    k.Sesler.Clear(); k.next=k.clock; k.cd=0; k.Tick(0.01f);
    Check(k.ghost>=0,"hayalet gelmedi"); Check(k.Sesler.Count==1&&k.Sesler[0]==MisafirKural.SesTelefon,"hayalet zili");
    k.Sesler.Clear(); for(int i=0;i<60;i++) k.Tick(1/60f); Check(!k.Sesler.Contains(MisafirKural.SesTelefon),"canli modda ikinci zil");
    // bulmadan kes: tık
    k.Sesler.Clear(); if(k.cam!=k.ghost){ k.Cut(); Check(k.Sesler.SequenceEqual(new[]{MisafirKural.SesTik}),"bulmadan kes sesi"); }
    // kamera değişimi: statik
    k.Sesler.Clear(); k.SetCam(k.ghost); Check(k.Sesler.SequenceEqual(new[]{MisafirKural.SesStatik}),"kamera sesi"); Check(k.found,"bulunamadi");
    k.Sesler.Clear(); Check(!k.SetCam(k.ghost) && k.Sesler.Count==0,"ayni kameraya gecis ses cikardi");
    // yanlış hat: hata sesi
    int yanlis=(k.DogruHat+1)%4; k.SetCam(yanlis); k.Sesler.Clear(); float a0=k.alarm; k.Cut(); Check(k.Sesler.SequenceEqual(new[]{MisafirKural.SesHata}),"yanlis hat sesi"); Check(Math.Abs(k.alarm-(a0-2))<1e-4,"yanlis hat 2 sn");
    // doğru hat: onay
    k.SetCam(k.DogruHat); k.Sesler.Clear(); int sc=k.score; k.Cut(); Check(k.Sesler.SequenceEqual(new[]{MisafirKural.SesOnay}),"dogru hat sesi"); Check(k.score==sc+60 && k.ghost<0 && k.cam==k.room,"dogru hat sonucu");
    // ters kayıt: çift zil
    var k2=Yeni(new Random(5),2); k2.Begin(); for(int i=0;i<60;i++) k2.Tick(1/60f); k2.next=k2.clock; k2.Sesler.Clear(); k2.Tick(0.01f);
    Check(k2.mode==1,"gece2 ters degil"); for(int i=0;i<60;i++) k2.Tick(1/60f);
    Check(k2.Sesler.Count(s=>s==MisafirKural.SesTelefon)==2,"ters kayitta cift zil yok: "+string.Join(",",k2.Sesler));
    Check(k2.DogruHat==(k2.ghost+2)%4,"ters eslesme");
    // ihlal: ihlal sesi, ikinci ihlalde gecikmeli kapanış (aynı karede üst üste değil)
    k2.Sesler.Clear(); k2.alarm=0.001f; k2.Tick(0.01f);
    Check(k2.Sesler.SequenceEqual(new[]{MisafirKural.SesIhlal}),"ihlal sesi "+string.Join(",",k2.Sesler)); Check(k2.miss==1 && k2.fade>0,"ihlal durumu");
    k2.next=k2.clock; k2.Tick(0.01f); k2.Sesler.Clear(); k2.alarm=0.001f; k2.Tick(0.01f);
    Check(k2.Sesler.SequenceEqual(new[]{MisafirKural.SesIhlal}) && k2.Donuk && k2.page==MisafirKural.Oyun,"ikinci ihlal ses="+string.Join(",",k2.Sesler)+" donuk="+k2.Donuk+" page="+k2.page+" miss="+k2.miss+" ghost="+k2.ghost+" events="+k2.events);
    k2.Sesler.Clear(); Check(!k2.Effect(0) && !k2.SetCam((k2.cam+1)%4),"donukken girdi kabul edildi");
    for(int i=0;i<100;i++) k2.Tick(1/60f);
    Check(k2.page==MisafirKural.Kayip && k2.lossKind==MisafirKural.KayipIhlal,"ihlal kaybi");
    Check(k2.Sesler.SequenceEqual(new[]{MisafirKural.SesKapanis}),"kapanis sesi "+string.Join(",",k2.Sesler));
    // ikinci şans
    Check(k2.CanRevive,"ikinci sans yok"); k2.Sesler.Clear(); Check(k2.Revive(),"revive");
    Check(k2.page==MisafirKural.Oyun && k2.miss==1 && k2.panic==40 && k2.Sesler.SequenceEqual(new[]{MisafirKural.SesOnay}),"revive durumu");
    k2.page=MisafirKural.Kayip; k2.lossKind=MisafirKural.KayipIhlal; Check(!k2.CanRevive,"ikinci sans iki kez");
    var k8=Yeni(new Random(8),2); k8.Begin(); for(int i=0;i<60;i++) k8.Tick(1/60f); k8.next=k8.clock; k8.Tick(0.01f);
    k8.SetCam(k8.ghost); int yh=(k8.DogruHat+1)%4; k8.SetCam(yh); k8.Sesler.Clear(); for(int i=0;i<4;i++) k8.Cut(); k8.Tick(0.01f);
    Check(!(k8.Sesler.Contains(MisafirKural.SesTelefon)&&k8.Sesler.Contains(MisafirKural.SesIhlal)),"zil ve ihlal ayni karede: "+string.Join(",",k8.Sesler));
    // telefon: zil tekrar eder, ahize hikâye sonu (ikinci şans yok)
    var k3=Yeni(new Random(3),1); k3.Begin(); k3.page=MisafirKural.Telefon; k3.zil=MisafirKural.ZilAraligi; k3.Sesler.Clear();
    for(int i=0;i<(int)(60*7);i++) k3.Tick(1/60f); Check(k3.Sesler.Count(s=>s==MisafirKural.SesTelefon)==2,"telefon zil tekrari "+k3.Sesler.Count);
    k3.Sesler.Clear(); k3.PickUp(); Check(k3.page==MisafirKural.Kayip && !k3.CanRevive && k3.Sesler.SequenceEqual(new[]{MisafirKural.SesKapanis}),"ahize");
    // fişi çek: yetersiz puan / başarı
    var k4=Yeni(new Random(4),1); k4.Begin(); k4.page=MisafirKural.Telefon; k4.score=100; k4.Sesler.Clear(); k4.Settle();
    Check(k4.page==MisafirKural.Kayip && k4.lossKind==MisafirKural.KayipPuan && !k4.CanRevive && k4.Sesler.SequenceEqual(new[]{MisafirKural.SesKapanis}),"yetersiz puan");
    var k5=Yeni(new Random(4),1); k5.unlock=1; k5.Begin(); k5.page=MisafirKural.Telefon; k5.score=900; k5.Sesler.Clear(); k5.Settle();
    Check(k5.page==MisafirKural.Basari && k5.unlock==2 && k5.best==900 && k5.kaydet && k5.Sesler.SequenceEqual(new[]{MisafirKural.SesOnay}),"basari");
    k5.NextOrRetry(); Check(k5.night==2 && k5.page==MisafirKural.Brifing,"sonraki gece");
    // panik kaybı: efekt sesi ile kapanış aynı karede çalmaz
    var k6=Yeni(new Random(6),1); k6.Begin(); for(int i=0;i<60;i++) k6.Tick(1/60f); k6.panic=95; k6.Sesler.Clear(); k6.Effect(0);
    Check(k6.Sesler.SequenceEqual(new[]{MisafirKural.SesKapi}) && k6.Donuk,"panik efekti "+string.Join(",",k6.Sesler));
    k6.Sesler.Clear(); for(int i=0;i<100;i++) k6.Tick(1/60f);
    Check(k6.page==MisafirKural.Kayip && k6.lossKind==MisafirKural.KayipPanik && k6.Sesler.SequenceEqual(new[]{MisafirKural.SesKapanis}),"panik kaybi");
    // duraklatma zamanı durdurur
    var k7=Yeni(new Random(7),1); k7.Begin(); k7.Pause(); float c0=k7.clock; for(int i=0;i<600;i++) k7.Tick(1/60f); Check(k7.clock==c0 && k7.Sesler.Count==1,"duraklat");
    k7.Resume(); Check(k7.page==MisafirKural.Oyun,"devam");
    Console.WriteLine("Ses ve durum testleri bitti.");
  }
  // İyi oynayan bot
  static (bool kazandi,int puan,int kayip) IyiBot(int night,int seed,bool hataliOyna){
    var r=new Random(seed); var br=new Random(seed*7+1); var k=Yeni(r,night); k.Begin(); float tara=0; int adim=0;
    while(k.page==MisafirKural.Oyun||k.page==MisafirKural.Telefon){
      float dt=1/60f; k.Tick(dt); Degismez(k); k.Sesler.Clear(); adim++; if(adim>60*60*10){Check(false,"sonsuz dongu");break;}
      if(k.page==MisafirKural.Telefon){ if(br.NextDouble()<0.02) k.Settle(); continue; }
      if(k.Donuk) continue;
      if(k.ghost>=0){
        tara-=dt; if(tara>0) continue; tara=0.35f+(float)br.NextDouble()*0.3f;
        if(!k.found){ k.SetCam((k.cam+1)%4); }
        else if(k.cam!=k.DogruHat) k.SetCam(hataliOyna&&br.NextDouble()<0.3? (k.DogruHat+1)%4 : k.DogruHat);
        else k.Cut();
        continue;
      }
      if(k.cam!=k.room){ k.SetCam(k.room); continue; }
      if(k.EfektHazir && k.panic<62 && Math.Abs(k.pos-k.target)<=k.width*0.8f){
        int e = k.used!=k.room? k.room : (k.room+1+br.Next(3))%4; if(e==k.used) e=(e+1)%4; k.Effect(e);
      }
    }
    return (k.page==MisafirKural.Basari,k.score,k.lossKind);
  }
  // Rastgele tuşlayan bot (çökme ve tutarlılık için)
  static void RastgeleBot(int seed){
    var r=new Random(seed); var k=Yeni(r,1+seed%3); k.Begin(); int adim=0;
    while(adim++<60*200){
      double x=r.NextDouble();
      if(x<0.02) k.SetCam(r.Next(-1,5)); else if(x<0.03) k.Effect(r.Next(-1,5)); else if(x<0.035) k.Cut();
      else if(x<0.037) k.Pause(); else if(x<0.045) k.Resume(); else if(x<0.047) k.PickUp(); else if(x<0.049) k.Settle();
      else if(x<0.05) k.Revive(); else if(x<0.0502 && (k.page==MisafirKural.Kayip||k.page==MisafirKural.Basari)){ k.NextOrRetry(); k.Begin(); }
      k.Tick((float)(r.NextDouble()*0.1)); Degismez(k); k.Sesler.Clear();
    }
  }
  static void Main(){
    SesTestleri();
    for(int n=1;n<=3;n++){
      int kaz=0, N=2000; var kay=new int[5]; long top=0;
      for(int s=0;s<N;s++){ var (w,p,l)=IyiBot(n,s+n*10000,false); if(w)kaz++; else kay[l]++; top+=p; }
      int kaz2=0; for(int s=0;s<N;s++){ if(IyiBot(n,s+n*20000,true).kazandi) kaz2++; }
      Console.WriteLine($"Gece {n}: iyi bot %{kaz*100/N} kazandi (ort. puan {top/N}, hedef {MisafirKural.Goals[n-1]}) | kayiplar panik {kay[1]}, ihlal {kay[2]}, puan {kay[3]} | hatali bot %{kaz2*100/N}");
    }
    for(int s=0;s<3000;s++) RastgeleBot(s);
    Console.WriteLine("Rastgele bot: 3000 oyun x 12000 kare bitti.");
    Console.WriteLine(hata==0? "SONUC: 0 hata" : "SONUC: "+hata+" hata");
  }
}
