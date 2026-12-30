using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Media;
using GTA;
using GTA.Math;
using GTA.Native;

// OVERLYASMARO - تخريبات GTA V (وضع القصة). حطه بمجلد scripts. بيسمع على http://localhost:8767
// F6 = قائمة (جبل / باركور / سباق المطار / مود الشرطة) بالأسهم + Enter. مود الشرطة: UP شرطة / RIGHT سوات / LEFT هليكوبتر / DOWN وجهة. (قديم: 1 جبل / 2 باركور / 3 سباق المطار) (G بدء، H +دقيقة، Q/E تغيير المتسابق، V منظور، F7 خط البداية، F8 قلب الجهة)
// F6 قديم: 1 جبل / 2 باركور | F10 = حفظ الريسبن | القمة ثابتة | باركور الطيحة | أعلام الدول
// النسخة الجديدة: كادر فخم لصورة المرسل، دخان أحمر عند كل ريسبن، تفكيك السيارة، قفص حديد، تضاعف الهدايا، سيارات معدلة
public class OverlyAsmaroGTA : Script
{
    class Lbl { public Entity E; public string Name, Id; public float H, D; public DateTime Until; }
    class Junk { public Entity E; public DateTime Until; public bool Del; }
    class Sch { public DateTime At; public Action Do; }
    class Puff { public Entity E; public Vector3 P; public DateTime At; public float Sc; }

    readonly object L = new object();
    readonly object CL = new object();
    readonly Queue<Dictionary<string, string>> Q = new Queue<Dictionary<string, string>>();
    readonly Random R = new Random();
    readonly string Dir;
    readonly Dictionary<string, DateTime> Fx = new Dictionary<string, DateTime>();
    readonly Dictionary<string, int> BoostLvl = new Dictionary<string, int>();
    readonly Dictionary<string, int> Pw = new Dictionary<string, int>();
    readonly List<Lbl> Lbls = new List<Lbl>();
    readonly List<Junk> Junks = new List<Junk>();
    readonly List<Prop> Meteors = new List<Prop>();
    readonly List<Ped> Slaps = new List<Ped>();
    readonly List<Ped> Aliens = new List<Ped>();
    readonly List<Sch> Sched = new List<Sch>();
    readonly List<Puff> Puffs = new List<Puff>();
    readonly List<Dictionary<string, string>> Held = new List<Dictionary<string, string>>();
    readonly Dictionary<string, string> Cards = new Dictionary<string, string>();
    readonly List<string> OldCards = new List<string>();
    readonly Dictionary<string, object> SprCache = new Dictionary<string, object>();
    int CardVer;
    HttpListener Lst; string ListenErr; bool ListenOk, ReadyShown, ErrShown;
    bool Deferred, PtfxReq;
    DateTime MtEnd = DateTime.MinValue;
    bool MtOn = true, MtInit; int MtBase = 1200; public static int Wins, Losses; bool WasDead;
    Vector3 Bh;
    Vehicle LockV, WreckV;
    Entity FrzE;
    int Fr, CamOld = 1, PtfxH;
    Vector3 Spawn = new Vector3(-813f, 179f, 72.5f); bool HasSpawn = true;
    int Hp = 0;
    DateTime PushNext = DateTime.MinValue;
    static Vector3 Top = new Vector3(501.6f, 5603.9f, 797.9f);

    // تخريبات بتحط شي حدا اللاعب أو بتنقله: ما بتشتغل وهو بالقفص، بتنتظر لحد ما يخلص السجن
    static readonly HashSet<string> HoldSet = new HashSet<string>(new string[] { "ramp", "car", "bike", "modcar", "rotten", "rccar", "truck", "bus", "tank", "tankdrop", "copbike", "rpgbike", "monkeys", "gang", "gunman", "rpgguy", "alien", "clown", "fighter", "enemies", "ally", "slap", "ball", "plane", "plane_lazer", "angrycop", "swapcar", "randtp", "military", "funfair", "mt_tp", "parachute", "parkour" });

    static readonly string[] Cars = { "adder", "zentorno", "t20", "osiris", "turismor", "entityxf", "cheetah", "infernus", "banshee", "comet2", "jester", "vacca", "bullet", "voltic", "sultan", "elegy2", "italigtb", "nero", "tyrus", "reaper", "emerus", "neon", "pariah", "raiden" };
    static readonly string[] ModCars = { "sultanrs", "elegy2", "jester", "banshee", "kuruma", "futo", "buffalo2", "dominator", "gauntlet", "sentinel", "zion", "feltzer2", "schwarzer", "carbonizzare", "coquette", "massacro", "specter", "ninef", "alpha", "tampa", "comet2", "bestiagts", "furoregt", "lynx", "seven70", "verlierer2", "khamelion", "rapidgt", "surano", "penumbra" };
    static readonly string[] Bikes = { "bati", "sanchez", "akuma", "hakuchou", "double", "pcj", "ruffian", "nemesis", "bagger", "daemon" };
    static readonly string[] Guns = { "weapon_pistol", "weapon_combatpistol", "weapon_microsmg", "weapon_smg", "weapon_assaultrifle", "weapon_carbinerifle", "weapon_pumpshotgun", "weapon_sniperrifle", "weapon_rpg", "weapon_grenadelauncher", "weapon_minigun", "weapon_grenade", "weapon_stickybomb", "weapon_knife", "weapon_bat", "weapon_machete", "weapon_hominglauncher" };
    static readonly Vector3[] Spots = { new Vector3(-1336f, -3044f, 15f), new Vector3(-75f, -818f, 327f), new Vector3(1850f, 3680f, 35f), new Vector3(-100f, 6200f, 32f), new Vector3(-3150f, 1100f, 22f), new Vector3(1700f, 4800f, 43f), new Vector3(-1850f, -1230f, 14f), new Vector3(-410f, 1170f, 326f), new Vector3(711f, 1198f, 349f), new Vector3(2480f, 3770f, 42f), new Vector3(-1600f, -1000f, 14f), new Vector3(1130f, -645f, 57f) };

    public OverlyAsmaroGTA()
    {
        Dir = Path.Combine(Path.GetTempPath(), "asmaro_gta");
        try { Directory.CreateDirectory(Dir); } catch { }
        LoadSpawn(); RLoad(); LoadLook();
        Interval = 0;
        Tick += OnTick;
        KeyDown += OnKey;
        Aborted += OnAborted;
        Thread th = new Thread(Serve);
        th.IsBackground = true;
        th.Start();
    }

    // لما السكربت ينعاد تحميله (أو اللعبة تسكّره) لازم نسكّر المنفذ، وإلا النسخة الجديدة ما بتقدر تسمع
    void OnAborted(object sender, EventArgs e)
    {
        ListenOk = false;
        try { PolStop(); } catch { }
        try { MorningOff(); } catch { }
        try { PlumeClear(); P.IsPositionFrozen = false; } catch { }
        try { PkClear(); } catch { }
        try { RStop(); } catch { }
        try { if (Lst != null) { Lst.Stop(); Lst.Close(); } } catch { }
    }

    // ---------------- خادم HTTP (من الصفحة) ----------------
    static string ReadBody(HttpListenerRequest rq)
    {
        string b64 = new StreamReader(rq.InputStream).ReadToEnd();
        int i = b64.IndexOf(',');
        if (i >= 0) b64 = b64.Substring(i + 1);
        return b64;
    }

    void Serve()
    {
        HttpListener h = new HttpListener();
        h.Prefixes.Add("http://localhost:8767/");
        Lst = h;
        bool started = false;
        for (int i = 0; i < 40 && !started; i++)
        {
            try { h.Start(); started = true; }
            catch (Exception ex) { ListenErr = ex.Message; Thread.Sleep(500); }
        }
        if (!started) return;
        ListenErr = null; ListenOk = true;
        while (true)
        {
            HttpListenerContext c;
            try { c = h.GetContext(); } catch { break; }
            try
            {
                HttpListenerRequest rq = c.Request;
                HttpListenerResponse rs = c.Response;
                rs.AddHeader("Access-Control-Allow-Origin", "*");
                rs.AddHeader("Access-Control-Allow-Private-Network", "true");
                rs.AddHeader("Access-Control-Allow-Headers", "*");
                rs.AddHeader("Access-Control-Allow-Methods", "GET,POST,OPTIONS");
                string p = rq.Url.AbsolutePath;
                if (rq.HttpMethod == "OPTIONS") { rs.StatusCode = 204; rs.Close(); continue; }
                if (p == "/avatar")
                {
                    string id = Clean(rq.QueryString["id"]);
                    File.WriteAllBytes(Path.Combine(Dir, id + ".png"), Convert.FromBase64String(ReadBody(rq)));
                }
                else if (p == "/card")
                {
                    // كادر الاسم الجاهز (صورة PNG شفافة بتتعمل بالمتصفح)
                    string id = Clean(rq.QueryString["id"]);
                    byte[] png = Convert.FromBase64String(ReadBody(rq));
                    string avu = rq.QueryString["av"];
                    if (!string.IsNullOrEmpty(avu))
                    {
                        // المتصفح ما قدر يحمّل الصورة: اللعبة بتنزّلها بنفسها وبتركّبها تحت الكادر
                        string nk = rq.QueryString["n"] ?? "";
                        ThreadPool.QueueUserWorkItem(delegate { ComposeCard(id, png, avu, nk); });
                    }
                    else RegCard(id, png);
                }
                else if (p == "/av")
                {
                    string fp = Path.Combine(Dir, Clean(rq.QueryString["id"]) + ".png");
                    if (File.Exists(fp)) { byte[] bb = File.ReadAllBytes(fp); rs.ContentType = "image/png"; rs.OutputStream.Write(bb, 0, bb.Length); }
                    rs.Close(); continue;
                }
                else if (p == "/state")
                {
                    byte[] js = Encoding.UTF8.GetBytes("{\"wins\":" + Wins + ",\"losses\":" + Losses + ",\"mt\":" + (MtOn ? (int)Math.Max(0, (MtEnd - DateTime.Now).TotalSeconds) : -1) + ",\"feed\":[" + FeedJson() + "]}");
                    rs.ContentType = "application/json"; rs.OutputStream.Write(js, 0, js.Length); rs.Close(); continue;
                }
                else if (p == "/cmd")
                {
                    Dictionary<string, string> d = new Dictionary<string, string>();
                    foreach (string k in rq.QueryString.AllKeys) if (k != null) d[k] = rq.QueryString[k];
                    string da = d.ContainsKey("a") ? d["a"] : "";
                    if (da == "wins_add") Wins++; else if (da == "wins_sub") Wins--; else if (da == "wins_reset") { Wins = 0; Losses = 0; }
                    else lock (L) { if (Q.Count < 300) Q.Enqueue(d); }
                }
                byte[] ok = Encoding.UTF8.GetBytes("ok");
                rs.OutputStream.Write(ok, 0, ok.Length);
                rs.Close();
            }
            catch { }
        }
    }

    void RegCard(string id, byte[] png)
    {
        string fn;
        lock (CL) { CardVer++; fn = Path.Combine(Dir, "c_" + id + "_" + CardVer + ".png"); }
        File.WriteAllBytes(fn, png);
        lock (CL)
        {
            string old;
            if (Cards.TryGetValue(id, out old)) OldCards.Add(old);
            Cards[id] = fn;
        }
    }

    // مركز ونصف قطر الصورة الدايرية داخل الكادر (على مقياس 400x500)
    const float CardCx = 200f, CardCy = 190f, CardR = 140f;
    void ComposeCard(string id, byte[] cardPng, string url, string nick)
    {
        try
        {
            Bitmap av = null;
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | (SecurityProtocolType)192;
                using (WebClient wc = new WebClient())
                {
                    wc.Headers[HttpRequestHeader.UserAgent] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36";
                    wc.Headers[HttpRequestHeader.Referer] = "https://www.tiktok.com/";
                    byte[] b = wc.DownloadData(url);
                    using (MemoryStream ms = new MemoryStream(b))
                    using (System.Drawing.Image im = System.Drawing.Image.FromStream(ms)) av = new Bitmap(im);
                }
            }
            catch { av = null; }
            using (MemoryStream cs = new MemoryStream(cardPng))
            using (Bitmap card = new Bitmap(cs))
            using (Bitmap res = new Bitmap(card.Width, card.Height, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(res))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float k = card.Width / 400f;
                float cx = CardCx * k, cy = CardCy * k, r = CardR * k;
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(cx - r, cy - r, 2 * r, 2 * r);
                    g.SetClip(gp);
                    g.FillRectangle(new SolidBrush(Color.FromArgb(20, 6, 10)), cx - r, cy - r, 2 * r, 2 * r);
                    if (av != null)
                    {
                        float s = Math.Max(2 * r / av.Width, 2 * r / av.Height);
                        float w = av.Width * s, h = av.Height * s;
                        g.DrawImage(av, cx - w / 2f, cy - h / 2f, w, h);
                    }
                    else
                    {
                        using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(cx - r, cy - r), new PointF(cx + r, cy + r), Color.FromArgb(255, 59, 82), Color.FromArgb(125, 12, 27)))
                            g.FillRectangle(lb, cx - r, cy - r, 2 * r, 2 * r);
                        string ch = (nick != null && nick.Length > 0) ? nick.Substring(0, 1).ToUpper() : "?";
                        using (System.Drawing.Font f = new System.Drawing.Font("Tahoma", r * 0.9f, FontStyle.Bold, GraphicsUnit.Pixel))
                        using (StringFormat sf = new StringFormat())
                        {
                            sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                            g.DrawString(ch, f, Brushes.White, new RectangleF(cx - r, cy - r, 2 * r, 2 * r), sf);
                        }
                    }
                    g.ResetClip();
                }
                g.DrawImage(card, 0, 0, card.Width, card.Height);
                using (MemoryStream o = new MemoryStream()) { res.Save(o, ImageFormat.Png); RegCard(id, o.ToArray()); }
            }
            if (av != null) av.Dispose();
        }
        catch { }
    }

    static string Clean(string s)
    {
        StringBuilder sb = new StringBuilder();
        if (s != null) foreach (char ch in s) if (char.IsLetterOrDigit(ch) && ch < 128 || ch == '_' || ch == '-') sb.Append(ch);
        if (sb.Length == 0) return "x";
        return sb.Length > 40 ? sb.ToString(0, 40) : sb.ToString();
    }

    string CardOf(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        string f;
        lock (CL) { if (!Cards.TryGetValue(id, out f)) return null; }
        return f;
    }

    // ---------------- أدوات ----------------
    Ped P { get { return Game.Player.Character; } }
    float Rf(float a, float b) { return (float)(a + R.NextDouble() * (b - a)); }
    int T(Dictionary<string, string> c, int def) { int t; string s; if (c.TryGetValue("t", out s) && int.TryParse(s, out t) && t > 0) return t; return def; }
    // العدد = كم مرة انبعتت الهدية × العدد الأساسي
    int N(Dictionary<string, string> c, int def) { int n; string s; if (c.TryGetValue("n", out s) && int.TryParse(s, out n) && n > 0) return Math.Min(n, 150); return def; }
    // المدة × عدد التكرار (بتتجمع)
    int Du(Dictionary<string, string> c, int def) { return Math.Min(300, T(c, def) * Math.Min(N(c, 1), 20)); }
    void Ext(string n, int secs)
    {
        DateTime now = DateTime.Now;
        DateTime e = (Fx.ContainsKey(n) && Fx[n] > now) ? Fx[n] : now;
        e = e.AddSeconds(secs);
        if (e > now.AddSeconds(300)) e = now.AddSeconds(300);
        Fx[n] = e;
    }
    void SetPw(string k, Dictionary<string, string> c)
    {
        int n = N(c, 1), cur = 0;
        if (Fx.ContainsKey(k) && Pw.TryGetValue(k, out cur)) n = cur + n;
        Pw[k] = Math.Min(10, n);
    }
    int Pwr(string k) { int x; return Pw.TryGetValue(k, out x) ? x : 1; }

    void After(int ms, Action a) { Sch s = new Sch(); s.At = DateTime.Now.AddMilliseconds(ms); s.Do = a; Sched.Add(s); }
    // نفّذ f(i) لـ n مرة: أول شوية فوراً والباقي دفعات (عشان اللعبة ما تعلق)
    void Rep(int n, int first, int batch, int gap, Action<int> f)
    {
        n = Math.Min(n, 150);
        int i = 0;
        for (; i < n && i < first; i++) f(i);
        int step = 0;
        while (i < n)
        {
            step++;
            int from = i, to = Math.Min(n, i + batch);
            After(step * gap, delegate { for (int k = from; k < to; k++) f(k); });
            i = to;
        }
    }

    void SlapSound()
    {
        try
        {
            int sr = 22050, len = sr / 4; byte[] pcm = new byte[len * 2]; Random q = new Random();
            for (int i = 0; i < len; i++) { double env = Math.Exp(-i / (sr * 0.03)); short v = (short)((q.NextDouble() * 2 - 1) * 30000 * env); pcm[i * 2] = (byte)(v & 255); pcm[i * 2 + 1] = (byte)((v >> 8) & 255); }
            MemoryStream ms = new MemoryStream(); BinaryWriter w = new BinaryWriter(ms);
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + pcm.Length); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(sr); w.Write(sr * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(pcm.Length); w.Write(pcm); ms.Position = 0;
            new SoundPlayer(ms).Play();
        }
        catch { }
    }
    int SlapLeft; DateTime SlapNext = DateTime.MinValue; Dictionary<string, string> SlapC;
    void DoSlap()
    {
        Ped p = P;
        Ped s = Person("g_m_y_mexgoon_01", Front(1.3f) + new Vector3(0, 0, 0.3f), null, false);
        if (s != null) { s.Heading = p.Heading + 180f; Tag(s, SlapC, 1.2f, 4); Track(s, 4, true); }
        SlapSound();
        Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, 1800, 1800, 0, false, false, false);
        p.Velocity = -p.ForwardVector * 6f + new Vector3(0, 0, 3f);
        p.Health = Math.Max(p.Health - 10, Math.Min(p.Health, 101));
        Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "HAND_SHAKE", 1.2f);
    }
    string Get(Dictionary<string, string> c, string k) { string s; return c.TryGetValue(k, out s) ? s : ""; }
    int Hs(string w) { return Function.Call<int>(Hash.GET_HASH_KEY, w); }
    void Keep(Ped x) { Function.Call(Hash.SET_PED_KEEP_TASK, x.Handle, true); }
    void Sub(string s) { Function.Call((Hash)0xB87A37EEB7FAA67DUL, "STRING"); Function.Call((Hash)0x6C188BE134E074AAUL, s); Function.Call((Hash)0x9D77056A530643F6UL, 2500, true); }
    int Wanted { get { return Function.Call<int>(Hash.GET_PLAYER_WANTED_LEVEL, Game.Player.Handle); } set { Function.Call(Hash.SET_PLAYER_WANTED_LEVEL, Game.Player.Handle, value, false); Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player.Handle, false); } }
    Vector3 Front(float d) { return P.Position + P.ForwardVector * d; }
    float Head(Vector3 d) { return (float)(Math.Atan2(-d.X, d.Y) * 180.0 / Math.PI); }
    bool Ok(Entity e) { return e != null && e.Exists(); }
    void Boom(Vector3 v, int type, float sc) { Function.Call(Hash.ADD_EXPLOSION, v.X, v.Y, v.Z, type, sc, true, false, 1.0f, false); }
    void Start(string n, int secs) { Fx[n] = DateTime.Now.AddSeconds(secs); }

    void Track(Entity e, int secs, bool del)
    {
        if (e == null) return;
        Junk j = new Junk(); j.E = e; j.Until = DateTime.Now.AddSeconds(secs); j.Del = del; Junks.Add(j);
        if (Junks.Count > 200) Trim();
    }
    // لو كتير كيانات بالعالم: امسح الأقدم (ما عدا سيارة اللاعب)
    void Trim()
    {
        int guard = 0;
        while (Junks.Count > 160 && guard++ < 60)
        {
            Junk o = Junks[0]; Junks.RemoveAt(0);
            if (!Ok(o.E)) continue;
            if (P.IsInVehicle() && P.CurrentVehicle == o.E) continue;
            try { o.E.Delete(); } catch { }
        }
    }

    void Tag(Entity e, Dictionary<string, string> c, float h, int secs = 40)
    {
        if (e == null || c == null) return;
        string u = Get(c, "u"), id = Get(c, "id");
        if (u == "" && id == "") return;
        Lbl l = new Lbl(); l.E = e; l.Name = u; l.Id = Clean(id); l.H = h; l.Until = DateTime.Now.AddHours(2);
        Lbls.Add(l);
    }

    // ---------------- بخار عند كل ريسبن ----------------
    void RedPuff(Vector3 r, float sc)
    {
        Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
        Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
        Function.Call(Hash.SET_PARTICLE_FX_NON_LOOPED_COLOUR, 0.92f, 0.94f, 1f);
        Function.Call(Hash.START_PARTICLE_FX_NON_LOOPED_AT_COORD, "exp_grd_grenade_smoke", r.X, r.Y, r.Z, 0f, 0f, 0f, sc, false, false, false);
    }
    DateTime MagicWin = DateTime.MinValue; int MagicN;
    static readonly string[] MagicFx = { "scr_indep_firework_starburst", "scr_indep_firework_shotburst", "scr_indep_firework_trailburst" };
    void Magic(Vector3 q, float sc)
    {
        // سقف 4 مفرقعات بالثانية حتى ما تعلق اللعبة
        if (DateTime.Now > MagicWin) { MagicWin = DateTime.Now.AddSeconds(1); MagicN = 0; }
        if (++MagicN > 4) return;
        Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "scr_indep_fireworks");
        for (int i = 0; i < 2; i++)
        {
            Function.Call(Hash.USE_PARTICLE_FX_ASSET, "scr_indep_fireworks");
            Function.Call(Hash.SET_PARTICLE_FX_NON_LOOPED_COLOUR, Rf(0.3f, 1f), Rf(0.1f, 1f), Rf(0.3f, 1f));
            Function.Call(Hash.START_PARTICLE_FX_NON_LOOPED_AT_COORD, MagicFx[R.Next(MagicFx.Length)], q.X + Rf(-1f, 1f), q.Y + Rf(-1f, 1f), q.Z + 1.2f + i, 0f, 0f, 0f, 0.25f + sc * 0.04f, false, false, false);
        }
    }
    void Spawned(Entity e, float sc)
    {
        if (e == null) return;
        Plume(e, new Vector3(0f, e is Vehicle ? -2.0f : -0.3f, 0f), "exp_grd_flare", e is Vehicle ? 2.2f : 1.3f, RandColor(), 3.0);
        DateTime now = DateTime.Now;
        Magic(e.Position, sc);
        for (int i = 0; i < 14; i++)
        {
            Puff pf = new Puff(); pf.E = e;
            double a = R.NextDouble() * 6.283; float rr = Rf(0f, sc * 0.4f);
            pf.P = new Vector3((float)Math.Cos(a) * rr, (float)Math.Sin(a) * rr, Rf(-0.2f, 0.8f));
            pf.At = now.AddMilliseconds(i * 140); pf.Sc = Rf(3.4f, 5.2f) * (sc / 3.2f);
            Puffs.Add(pf);
        }
        if (Puffs.Count > 300) Puffs.RemoveRange(0, Puffs.Count - 300);
    }
    void SmokeAtPos(Vector3 pos, float sc)
    {
        DateTime now = DateTime.Now;
        for (int i = 0; i < 6; i++)
        {
            Puff pf = new Puff(); pf.E = null;
            double a = R.NextDouble() * 6.283; float rr = Rf(0f, sc * 0.4f);
            pf.P = pos + new Vector3((float)Math.Cos(a) * rr, (float)Math.Sin(a) * rr, Rf(-0.2f, 0.8f));
            pf.At = now.AddMilliseconds(i * 85); pf.Sc = Rf(2.8f, 4.4f) * (sc / 3.2f);
            Puffs.Add(pf);
        }
    }

    Vehicle Car(string m, Vector3 pos, float heading, bool smoke = true)
    {
        Model md = new Model(m);
        if (!md.IsValid) return null;
        md.Request(3000);
        Vehicle v = World.CreateVehicle(md, pos, heading);
        md.MarkAsNoLongerNeeded();
        if (v != null) { Track(v, 240, false); if (smoke) Spawned(v, 4.6f); }
        return v;
    }

    Prop MkProp(string m, Vector3 pos, bool dyn = false, bool ground = true, bool smoke = true)
    {
        Model md = new Model(m);
        if (!md.IsValid) return null;
        md.Request(3000);
        Prop pr = World.CreateProp(md, pos, dyn, ground);
        md.MarkAsNoLongerNeeded();
        if (pr != null && smoke) Spawned(pr, 3.2f);
        return pr;
    }

    Ped Person(string m, Vector3 pos, string weapon, bool hostile, bool smoke = true)
    {
        Model md = new Model(m);
        if (!md.IsValid) return null;
        md.Request(3000);
        Ped ped = World.CreatePed(md, pos);
        md.MarkAsNoLongerNeeded();
        if (ped == null) return null;
        if (weapon != null) Function.Call(Hash.GIVE_WEAPON_TO_PED, ped.Handle, Hs(weapon), 500, false, true);
        if (hostile)
        {
            Keep(ped);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped.Handle, 46, true);
            Function.Call(Hash.TASK_COMBAT_PED, ped.Handle, P.Handle, 0, 16);
        }
        Track(ped, 120, false);
        if (smoke) Spawned(ped, 2.4f);
        return ped;
    }

    // السيارة بتتبدل مكان سيارتك الحالية (ما بتطلع سيارة قدامك)
    Vehicle GiveCar(string[] list)
    {
        Vector3 pos = P.Position + new Vector3(0, 0, 0.8f); float hd = P.Heading;
        Vehicle old = P.IsInVehicle() ? P.CurrentVehicle : null;
        if (old != null) { pos = old.Position + new Vector3(0, 0, 0.5f); hd = old.Heading; }
        Vehicle v = null;
        for (int i = 0; i < 8 && v == null; i++)
            v = Car(list[R.Next(list.Length)], pos, hd);
        if (v == null) return null;
        if (old != null) { v.Velocity = old.Velocity; SmokeAtPos(old.Position, 4.6f); old.Delete(); }
        P.SetIntoVehicle(v, VehicleSeat.Driver);
        Tune(v);
        CarShow(v);
        return v;
    }

    // سيارات زيادة حواليك لما تنبعت الهدية أكتر من مرة
    void Extras(string[] list, int n, bool tune)
    {
        n = Math.Min(n, 14);
        for (int i = 0; i < n; i++)
        {
            int ii = i;
            After(250 + ii * 260, delegate
            {
                double an = R.NextDouble() * 6.283; float rd = Rf(7f, 11f);
                Vector3 pos = P.Position + new Vector3((float)Math.Cos(an) * rd, (float)Math.Sin(an) * rd, 0.7f);
                Vehicle x = null;
                for (int t = 0; t < 6 && x == null; t++) x = Car(list[R.Next(list.Length)], pos, Rf(0f, 360f));
                if (x != null && tune) Tune(x);
            });
        }
    }

    // سيارة بسايق بتطارد اللاعب
    Vehicle Chaser(string vm, string pm, string weapon, float dist, float speed, bool combat)
    {
        Vector3 pos = World.GetNextPositionOnStreet(P.Position + P.ForwardVector * dist);
        Vehicle v = Car(vm, pos, Head(P.Position - pos));
        if (v == null) return null;
        Ped d = Person(pm, pos, weapon, false, false);
        if (d == null) return v;
        d.SetIntoVehicle(v, VehicleSeat.Driver);
        Keep(d);
        if (combat) { Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, d.Handle, 46, true); Function.Call(Hash.TASK_COMBAT_PED, d.Handle, P.Handle, 0, 16); }
        else Function.Call(Hash.TASK_VEHICLE_CHASE, d.Handle, P.Handle);
        v.ForwardSpeed = speed;
        return v;
    }

    // الدبابة/الأتوبيس بينزلوا قريب (متر-مترين) فوق اللاعب
    void Drop(string vm, string pm, int i, Dictionary<string, string> c, float tagH)
    {
        Ped p = P; bool inV = p.IsInVehicle();
        float hgt = inV ? 3.2f : 2.3f;
        Vector3 pos = p.Position + new Vector3(0, 0, hgt);
        if (i > 0) { double an = R.NextDouble() * 6.283; pos = pos + new Vector3((float)Math.Cos(an) * 4.5f, (float)Math.Sin(an) * 4.5f, 0f); }
        Vehicle v = Car(vm, pos, p.Heading + Rf(-40f, 40f));
        if (v == null) return;
        v.Velocity = new Vector3(0, 0, -2f);
        Ped d = Person(pm, pos, null, false, false);
        if (d != null) { d.SetIntoVehicle(v, VehicleSeat.Driver); Keep(d); Function.Call(Hash.TASK_VEHICLE_CHASE, d.Handle, p.Handle); }
        if (i < 4) Tag(v, c, tagH);
    }

    void ManyOne(string[] models, string weapon, float r, Dictionary<string, string> c, bool hostile, bool label)
    {
        double a = R.NextDouble() * 6.283;
        Vector3 pos = P.Position + new Vector3((float)Math.Cos(a) * r, (float)Math.Sin(a) * r, 0.6f);
        Ped ped = Person(models[R.Next(models.Length)], pos, weapon, hostile);
        if (ped != null && label) Tag(ped, c, 1.2f);
        if (ped != null && !hostile)
        {
            Function.Call(Hash.SET_PED_RELATIONSHIP_GROUP_HASH, ped.Handle, Hs("PLAYER"));
            Function.Call(Hash.SET_PED_AS_GROUP_MEMBER, ped.Handle, Function.Call<int>(Hash.GET_PLAYER_GROUP, Game.Player.Handle));
        }
    }
    void Many(string[] models, string weapon, int n, float r, Dictionary<string, string> c, bool hostile)
    {
        Rep(n, 6, 5, 300, delegate(int k) { ManyOne(models, weapon, r, c, hostile, k == 0); });
    }

    // ---------------- الفضائيين (بس الفضائي الأصلي، سلاحهم بيدفّك) ----------------
    Ped AlienOne()
    {
        double an = R.NextDouble() * 6.283; float rd = Rf(11f, 16f);
        Vector3 pos = P.Position + new Vector3((float)Math.Cos(an) * rd, (float)Math.Sin(an) * rd, 0.6f);
        Model md = new Model("s_m_m_movalien_01");
        if (!md.IsValid) { Sub("~r~Alien model not found"); return null; }
        md.Request(4000);
        Ped ped = World.CreatePed(md, pos);
        md.MarkAsNoLongerNeeded();
        if (ped == null) return null;
        if (ped.Model.Hash != md.Hash) { ped.Delete(); Sub("~r~Alien model failed to load"); return null; }
        Function.Call(Hash.GIVE_WEAPON_TO_PED, ped.Handle, Hs("weapon_raypistol"), 500, false, true);
        Keep(ped);
        Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped.Handle, 46, true);
        Function.Call(Hash.TASK_COMBAT_PED, ped.Handle, P.Handle, 0, 16);
        Track(ped, 120, false);
        Spawned(ped, 2.6f);
        Aliens.Add(ped);
        return ped;
    }
    void SpawnAliens(Dictionary<string, string> c, int n)
    {
        Function.Call(Hash.SET_WEAPON_DAMAGE_MODIFIER, Game.GenerateHash("weapon_raypistol"), 0f);
        Rep(n, 4, 4, 350, delegate(int k) { Ped al = AlienOne(); if (al != null && k == 0) Tag(al, c, 1.2f); });
    }

    // ---------------- سيارة معدلة فخمة ----------------
    static readonly Color[] Paints = { Color.FromArgb(255, 200, 40), Color.FromArgb(225, 20, 35), Color.FromArgb(15, 15, 18), Color.FromArgb(245, 245, 250), Color.FromArgb(120, 40, 220), Color.FromArgb(0, 200, 255), Color.FromArgb(255, 80, 190), Color.FromArgb(30, 255, 120), Color.FromArgb(255, 120, 0) };
    void Tune(Vehicle v)
    {
        if (v == null) return;
        int h = v.Handle;
        try
        {
            Function.Call(Hash.SET_VEHICLE_MOD_KIT, h, 0);
            Function.Call(Hash.SET_VEHICLE_WHEEL_TYPE, h, R.Next(0, 8));
            for (int m = 0; m <= 16; m++)
            {
                int cnt = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, h, m);
                if (cnt > 0) Function.Call(Hash.SET_VEHICLE_MOD, h, m, cnt - 1, false);
            }
            Function.Call(Hash.TOGGLE_VEHICLE_MOD, h, 18, true);
            Function.Call(Hash.TOGGLE_VEHICLE_MOD, h, 20, true);
            Function.Call(Hash.TOGGLE_VEHICLE_MOD, h, 22, true);
            int wc = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, h, 23);
            if (wc > 0)
            {
                int wi = R.Next(wc);
                Function.Call(Hash.SET_VEHICLE_MOD, h, 23, wi, R.Next(2) == 0);
                Function.Call(Hash.SET_VEHICLE_MOD, h, 24, wi, R.Next(2) == 0);
            }
            Color col = Paints[R.Next(Paints.Length)];
            v.Mods.CustomPrimaryColor = col;
            v.Mods.CustomSecondaryColor = Paints[R.Next(Paints.Length)];
            Function.Call(Hash.SET_VEHICLE_WINDOW_TINT, h, 1);
            Function.Call(Hash.SET_VEHICLE_NUMBER_PLATE_TEXT, h, "ASMARO");
            Color nc = Paints[R.Next(Paints.Length)];
            Function.Call(Hash.SET_VEHICLE_TYRE_SMOKE_COLOR, h, nc.R, nc.G, nc.B);
            for (int i = 0; i < 4; i++) Function.Call((Hash)0x2AA720E4287BF269UL, h, i, true);
            Function.Call((Hash)0x8E0A582209A62695UL, h, nc.R, nc.G, nc.B);
        }
        catch { }
    }

    // ---------------- تفكيك السيارة (بدون انفجار) ----------------
    bool bwInit, bwOk; Hash bwHash;
    void BreakWheel(Vehicle v, int w)
    {
        if (!bwInit)
        {
            bwInit = true;
            try { bwHash = (Hash)Enum.Parse(typeof(Hash), "BREAK_OFF_VEHICLE_WHEEL"); bwOk = true; }
            catch
            {
                try { bwHash = (Hash)Enum.Parse(typeof(Hash), "_BREAK_OFF_VEHICLE_WHEEL"); bwOk = true; }
                catch { bwOk = false; }
            }
        }
        if (bwOk) Function.Call(bwHash, v.Handle, w, true, false, true, false);
        else Function.Call(Hash.SET_VEHICLE_TYRE_BURST, v.Handle, w, true, 1000f);
    }
    void Dismantle(Vehicle v)
    {
        if (!Ok(v)) return;
        int h = v.Handle;
        WreckV = v;
        // بلا انفجار ولا حريق
        Function.Call(Hash.SET_ENTITY_PROOFS, h, false, true, true, false, false, true, true, false);
        Function.Call(Hash.SET_VEHICLE_PETROL_TANK_HEALTH, h, 1000f);
        Start("wreck", 30);
        for (int i = 0; i < 7; i++) Function.Call(Hash.SET_VEHICLE_DAMAGE, h, Rf(-1f, 1f), Rf(-2f, 2f), Rf(-0.2f, 0.6f), 300f, 300f, true);
        v.Velocity = v.Velocity + new Vector3(0, 0, 2.5f);
        // الزجاج
        After(120, delegate { if (Ok(v)) for (int w = 0; w < 8; w++) Function.Call(Hash.SMASH_VEHICLE_WINDOW, v.Handle, w); });
        // الأبواب وحدة وحدة، بعدين الغطا والشنطة (بتوقع وبتضل مرمية)
        int[] parts = { 0, 1, 2, 3, 4, 5 };
        for (int i = 0; i < parts.Length; i++)
        {
            int idx = parts[i];
            After(300 + i * 330, delegate
            {
                if (!Ok(v)) return;
                Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN, v.Handle, idx, false);
                Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "HAND_SHAKE", 0.4f);
            });
        }
        // المحرك بيطلع من الغطا
        After(1500, delegate
        {
            if (!Ok(v)) return;
            Vector3 ep = v.GetOffsetPosition(new Vector3(0f, 1.5f, 0.7f));
            Prop en = MkProp("prop_car_engine_01", ep, true, false, false);
            if (en != null)
            {
                en.Velocity = v.ForwardVector * 4f + new Vector3(Rf(-1f, 1f), Rf(-1f, 1f), 6f);
                Track(en, 90, true);
                Spawned(en, 2.4f);
            }
            v.EngineHealth = 120f;
            Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, false, true, true);
            Function.Call(Hash.SET_VEHICLE_UNDRIVEABLE, v.Handle, true);
        });
        // الدواليب (للسيارات بس)
        bool bike = false;
        try { bike = v.Model.IsBike; } catch { }
        int[] wheels = bike ? new int[] { 0, 1 } : new int[] { 0, 1, 4, 5 };
        for (int i = 0; i < wheels.Length; i++)
        {
            int wi = wheels[i];
            After(2300 + i * 300, delegate { if (Ok(v)) BreakWheel(v, wi); });
        }
        // دخان أحمر من مكان المحرك
        for (int i = 0; i < 8; i++)
        {
            Puff pf = new Puff(); pf.E = v; pf.P = new Vector3(Rf(-0.4f, 0.4f), 1.6f, 0.6f);
            pf.At = DateTime.Now.AddMilliseconds(1600 + i * 220); pf.Sc = Rf(2.6f, 3.6f);
            Puffs.Add(pf);
        }
    }

    // ---------------- قفص حديد ----------------
    Vector3 CageC, CamPos; DateTime CageUntil; string CageName = "", CageId = ""; float CageS = 2f;
    bool Caged { get { return Fx.ContainsKey("cage"); } }
    void BuildCage(int secs, Dictionary<string, string> c)
    {
        string nn = Get(c, "nm"); if (nn == "") nn = Get(c, "u");
        string cid = Clean(Get(c, "id"));
        DateTime now = DateTime.Now;
        if (Caged && now < CageUntil)
        {
            CageUntil = CageUntil.AddSeconds(secs);
            if (CageUntil > now.AddHours(1)) CageUntil = now.AddHours(1);
            Fx["cage"] = CageUntil; CageName = nn; CageId = cid;
            Sub("~r~+" + secs + "s JAIL"); return;
        }
        CageC = P.Position; CageS = P.IsInVehicle() ? 3.1f : 2.0f;
        CageUntil = now.AddSeconds(secs); CageName = nn; CageId = cid;
        Fx["cage"] = CageUntil; Sub("~r~CAGED! " + secs + "s");
    }
    void ReduceCage(int secs)
    {
        if (!Caged) { Sub("~y~Nobody is in jail"); return; }
        CageUntil = CageUntil.AddSeconds(-secs);
        Fx["cage"] = CageUntil;
        if (CageUntil <= DateTime.Now) Sub("~g~Jail cancelled"); else Sub("~g~-" + secs + "s JAIL");
    }
    void EndCage()
    {
        if (Held.Count > 0)
        {
            lock (L) { foreach (Dictionary<string, string> hc in Held) Q.Enqueue(hc); }
            Held.Clear();
        }
    }

    static readonly Vector3[] Nrm = { new Vector3(1, 0, 0), new Vector3(-1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, -1, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1) };
    static readonly float[] Shade = { 0.80f, 0.55f, 0.95f, 0.65f, 1.25f, 0.45f };
    // صندوق 3D (بيبين بس الأوجه اللي قدام الكاميرا) عشان الحديد يبين فيه سماكة
    void Box(Vector3 c, float hx, float hy, float hz, int cr, int cg, int cb)
    {
        for (int f = 0; f < 6; f++)
        {
            Vector3 n = Nrm[f];
            Vector3 fc = new Vector3(c.X + n.X * hx, c.Y + n.Y * hy, c.Z + n.Z * hz);
            Vector3 to = new Vector3(CamPos.X - fc.X, CamPos.Y - fc.Y, CamPos.Z - fc.Z);
            if (to.X * n.X + to.Y * n.Y + to.Z * n.Z <= 0f) continue;
            float sh = Shade[f];
            int rr = Math.Min(255, (int)(cr * sh)), gg = Math.Min(255, (int)(cg * sh)), bb = Math.Min(255, (int)(cb * sh));
            Vector3 p0, p1, p2, p3;
            if (f < 2)
            {
                float x = c.X + n.X * hx;
                p0 = new Vector3(x, c.Y - hy, c.Z - hz); p1 = new Vector3(x, c.Y + hy, c.Z - hz);
                p2 = new Vector3(x, c.Y + hy, c.Z + hz); p3 = new Vector3(x, c.Y - hy, c.Z + hz);
            }
            else if (f < 4)
            {
                float y = c.Y + n.Y * hy;
                p0 = new Vector3(c.X - hx, y, c.Z - hz); p1 = new Vector3(c.X + hx, y, c.Z - hz);
                p2 = new Vector3(c.X + hx, y, c.Z + hz); p3 = new Vector3(c.X - hx, y, c.Z + hz);
            }
            else
            {
                float z = c.Z + n.Z * hz;
                p0 = new Vector3(c.X - hx, c.Y - hy, z); p1 = new Vector3(c.X + hx, c.Y - hy, z);
                p2 = new Vector3(c.X + hx, c.Y + hy, z); p3 = new Vector3(c.X - hx, c.Y + hy, z);
            }
            Quad(p0, p1, p2, p3, rr, gg, bb);
        }
    }

    void DrawCage()
    {
        float s = CageS, h = 3.4f; Vector3 o = CageC + new Vector3(0, 0, -1.0f);
        CamPos = Function.Call<Vector3>(Hash.GET_GAMEPLAY_CAM_COORD);
        int ir = 66, ig = 68, ib = 78;
        // أرضية حديد
        Box(o + new Vector3(0, 0, 0.04f), s + 0.14f, s + 0.14f, 0.04f, 42, 44, 50);
        // أعمدة الزوايا (سميكة)
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
                Box(o + new Vector3(sx * s, sy * s, h / 2f), 0.14f, 0.14f, h / 2f, 56, 58, 66);
        // قضبان الجدران
        int nb = (int)(s * 2f / 0.36f);
        for (int i = 1; i < nb; i++)
        {
            float t = -s + i * (2f * s / nb);
            Box(o + new Vector3(t, -s, h / 2f), 0.045f, 0.045f, h / 2f, ir, ig, ib);
            Box(o + new Vector3(t, s, h / 2f), 0.045f, 0.045f, h / 2f, ir, ig, ib);
            Box(o + new Vector3(-s, t, h / 2f), 0.045f, 0.045f, h / 2f, ir, ig, ib);
            Box(o + new Vector3(s, t, h / 2f), 0.045f, 0.045f, h / 2f, ir, ig, ib);
        }
        // القضبان الأفقية (تحت/نص/فوق)
        float[] zs = { 0.22f, h * 0.5f, h - 0.1f };
        for (int k = 0; k < zs.Length; k++)
        {
            float z = zs[k];
            Box(o + new Vector3(0, -s, z), s, 0.07f, 0.07f, 74, 76, 86);
            Box(o + new Vector3(0, s, z), s, 0.07f, 0.07f, 74, 76, 86);
            Box(o + new Vector3(-s, 0, z), 0.07f, s, 0.07f, 74, 76, 86);
            Box(o + new Vector3(s, 0, z), 0.07f, s, 0.07f, 74, 76, 86);
        }
        // السقف
        int rb = (int)(s * 2f / 0.5f);
        for (int i = 1; i < rb; i++)
        {
            float t = -s + i * (2f * s / rb);
            Box(o + new Vector3(t, 0, h), 0.05f, s, 0.05f, ir, ig, ib);
            Box(o + new Vector3(0, t, h + 0.1f), s, 0.05f, 0.05f, ir, ig, ib);
        }
        // شريط نيون أحمر على الحافة العلوية + قفل دهبي
        float nz = h - 0.1f + 0.085f;
        Box(o + new Vector3(0, -s, nz), s, 0.025f, 0.012f, 255, 40, 55);
        Box(o + new Vector3(0, s, nz), s, 0.025f, 0.012f, 255, 40, 55);
        Box(o + new Vector3(-s, 0, nz), 0.025f, s, 0.012f, 255, 40, 55);
        Box(o + new Vector3(s, 0, nz), 0.025f, s, 0.012f, 255, 40, 55);
        Box(o + new Vector3(0, -s - 0.12f, h * 0.5f), 0.14f, 0.07f, 0.17f, 212, 175, 55);
        Box(o + new Vector3(0, -s - 0.12f, h * 0.5f + 0.24f), 0.08f, 0.03f, 0.07f, 190, 155, 40);

        // لوحة المرسل (صورة + اسم) فوق القفص + الوقت
        int left = (int)Math.Max(0, (CageUntil - DateTime.Now).TotalSeconds);
        Vector3 top = o + new Vector3(0, 0, h + 0.9f);
        OutputArgument ox = new OutputArgument(), oy = new OutputArgument();
        if (Function.Call<bool>((Hash)0x34E82F05DF2974F5UL, top.X, top.Y, top.Z, ox, oy))
        {
            float sx0 = ox.GetResult<float>(), sy0 = oy.GetResult<float>();
            float dist = P.Position.DistanceTo(top);
            float hN = Math.Max(0.07f, Math.Min(0.2f, 0.24f * (10f / Math.Max(dist, 6f))));
            string cf = CardOf(CageId);
            if (cf == null || !DrawCard(cf, sx0, sy0, hN)) DrawFallback(sx0, sy0, CageId, CageName);
            Txt((left / 60).ToString("00") + ":" + (left % 60).ToString("00"), sx0, sy0 + 0.004f, 0.5f, 255, 200, 70);
        }
    }

    // ---------------- كادر صورة المرسل (صورة PNG جاهزة من المتصفح) ----------------
    Type SprType; ConstructorInfo SprCtor; MethodInfo SprDraw; PropertyInfo SprPos, SprSize;
    bool SprInit, SprOk, SprScaled, SprWarned; int SprBad;
    void InitSpr()
    {
        SprInit = true;
        try
        {
            Assembly asm = typeof(Script).Assembly;
            SprType = asm.GetType("GTA.UI.CustomSprite");
            if (SprType == null) return;
            SprCtor = SprType.GetConstructor(new Type[] { typeof(string), typeof(SizeF), typeof(PointF) });
            MethodInfo sd = SprType.GetMethod("ScaledDraw", Type.EmptyTypes);
            if (sd != null) { SprDraw = sd; SprScaled = true; }
            else { SprDraw = SprType.GetMethod("Draw", Type.EmptyTypes); SprScaled = false; }
            SprPos = SprType.GetProperty("Position"); SprSize = SprType.GetProperty("Size");
            SprOk = SprCtor != null && SprDraw != null && SprPos != null && SprSize != null;
        }
        catch { SprOk = false; }
    }
    // (nx, ny) = نقطة منتصف أسفل الكادر على الشاشة (0..1)، hN = ارتفاع الكادر نسبة لارتفاع الشاشة
    bool DrawCard(string file, float nx, float ny, float hN)
    {
        if (!SprInit) InitSpr();
        if (!SprOk || file == null) return false;
        try
        {
            object s;
            if (!SprCache.TryGetValue(file, out s))
            {
                if (!File.Exists(file)) return false;
                s = SprCtor.Invoke(new object[] { file, new SizeF(10f, 10f), new PointF(0f, 0f) });
                SprCache[file] = s;
            }
            float w0, h0;
            if (SprScaled) { w0 = 720f * Function.Call<float>(Hash.GET_ASPECT_RATIO, false); h0 = 720f; }
            else
            {
                OutputArgument rx = new OutputArgument(), ry = new OutputArgument();
                Function.Call(Hash.GET_ACTUAL_SCREEN_RESOLUTION, rx, ry);
                w0 = rx.GetResult<int>(); h0 = ry.GetResult<int>();
            }
            float hh = h0 * hN, ww = hh * 0.8f;
            SprPos.SetValue(s, new PointF(nx * w0 - ww / 2f, ny * h0 - hh), null);
            SprSize.SetValue(s, new SizeF(ww, hh), null);
            SprDraw.Invoke(s, null);
            return true;
        }
        catch { SprBad++; if (SprBad > 6) SprOk = false; return false; }
    }

    // احتياطي لو نسخة ScriptHookVDotNet قديمة وما بتدعم الصور
    const int AvN = 14;
    readonly Dictionary<string, Color[,]> AvCache = new Dictionary<string, Color[,]>();
    readonly Dictionary<string, DateTime> AvTs = new Dictionary<string, DateTime>();
    Color[,] AvGrid(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        try
        {
            string f = Path.Combine(Dir, Clean(id) + ".png"); if (!File.Exists(f)) return null;
            DateTime ts = File.GetLastWriteTimeUtc(f);
            Color[,] g; DateTime old;
            if (AvCache.TryGetValue(id, out g) && AvTs.TryGetValue(id, out old) && old == ts) return g;
            using (Bitmap src = new Bitmap(f))
            {
                g = new Color[AvN, AvN];
                for (int y = 0; y < AvN; y++) for (int x = 0; x < AvN; x++)
                    g[x, y] = src.GetPixel(Math.Min(src.Width - 1, (int)((x + 0.5f) * src.Width / AvN)), Math.Min(src.Height - 1, (int)((y + 0.5f) * src.Height / AvN)));
            }
            AvCache[id] = g; AvTs[id] = ts; return g;
        }
        catch { return null; }
    }
    void DrawFallback(float ox, float oy, string id, string name)
    {
        Color[,] g = AvGrid(id);
        float H = 0.075f, W = H * 9f / 16f; float cy = oy - H / 2f - 0.03f;
        if (g != null)
        {
            Rect(ox, cy, W + 0.012f, H + 0.02f, 212, 175, 55, 255);
            Rect(ox, cy, W + 0.005f, H + 0.008f, 20, 10, 12, 255);
            for (int y = 0; y < AvN; y++) for (int x = 0; x < AvN; x++)
            {
                Color k = g[x, y]; if (k.A < 90) continue;
                Rect(ox - W / 2f + (x + 0.5f) * W / AvN, cy - H / 2f + (y + 0.5f) * H / AvN, W / AvN + 0.0004f, H / AvN + 0.0006f, k.R, k.G, k.B, 255);
            }
        }
        if (name != null && name != "") Txt(name, ox, oy - 0.012f, 0.6f, 255, 255, 255);
    }

    // ---- من بعت التخريبة (بيظهر بالأوفرلاي: صورة + اسم + وقت) ----
    class FeedI { public string A, U, Id; public DateTime Until; public int Secs; }
    readonly List<FeedI> Feeds = new List<FeedI>(); readonly object FL = new object();
    static string Js(string s) { return s == null ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ").Replace("\r", " "); }
    void AddFeed(Dictionary<string, string> c)
    {
        string a = Get(c, "a");
        if (a.StartsWith("mt_") || a.StartsWith("wins") || a.StartsWith("hp") || a.StartsWith("cp_")) return;
        string u = Get(c, "nm"); if (u == "") u = Get(c, "u");
        string id = Clean(Get(c, "id")); if (u == "" && id == "x") return;
        int t, secs = 6; if (int.TryParse(Get(c, "t"), out t) && t > 0) secs = Math.Min(t, 30);
        FeedI f = new FeedI(); f.A = a; f.U = u; f.Id = id; f.Secs = secs; f.Until = DateTime.Now.AddSeconds(secs);
        lock (FL) { Feeds.Add(f); if (Feeds.Count > 30) Feeds.RemoveAt(0); }
    }
    string FeedJson()
    {
        StringBuilder sb = new StringBuilder(); bool first = true; DateTime now = DateTime.Now;
        lock (FL)
        {
            Feeds.RemoveAll(x => x.Until < now);
            foreach (FeedI f in Feeds)
            {
                if (!first) sb.Append(','); first = false;
                sb.Append("{\"a\":\"").Append(Js(f.A)).Append("\",\"u\":\"").Append(Js(f.U)).Append("\",\"id\":\"").Append(f.Id)
                  .Append("\",\"left\":").Append((int)Math.Max(0, (f.Until - now).TotalSeconds)).Append(",\"tot\":").Append(f.Secs).Append('}');
            }
        }
        return sb.ToString();
    }

    void TP(Vector3 pos)
    {
        Entity e = P.IsInVehicle() ? (Entity)P.CurrentVehicle : (Entity)P;
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, e.Handle, pos.X, pos.Y, pos.Z, false, false, true);
        e.IsPositionFrozen = true; FrzE = e; Start("freeze", 2);
    }

    // تيربو بيتراكم: كل تيربو إضافي بيزيد القوة والمدة

    // =====================================================================
    //  ===== تعديلات جديدة: كاميرا التيربو / رامب / كوكب / زلزال / فضائي / زومبي / تخريبات جديدة =====
    // =====================================================================

    // ---- كاميرا التيربو: تقرّب نتفة صغيرة وترجع مع رجّة خفيفة (إحساس الدفشة) ----
    DateTime KickT0 = DateTime.MinValue; float KickAmp = 1f; Camera KickCam;
    void CamKick(float m) { KickT0 = DateTime.Now; KickAmp = Math.Min(1.8f, 0.8f + 0.25f * m); }
    void CamTick()
    {
        try
        {
            double t = (DateTime.Now - KickT0).TotalMilliseconds;
            bool inCar = P.IsInVehicle();
            int vm = inCar ? Function.Call<int>(Hash.GET_FOLLOW_VEHICLE_CAM_VIEW_MODE) : Function.Call<int>(Hash.GET_FOLLOW_PED_CAM_VIEW_MODE);
            bool active = KickT0 != DateTime.MinValue && t >= 0 && t <= 560 && vm != 4;
            if (!active)
            {
                if (KickCam != null) { World.RenderingCamera = null; KickCam.Delete(); KickCam = null; }
                return;
            }
            if (KickCam == null)
            {
                if (World.RenderingCamera != null) return;
                KickCam = World.CreateCamera(GameplayCamera.Position, GameplayCamera.Rotation, GameplayCamera.FieldOfView);
            }
            float k;
            if (t < 140) { k = (float)(t / 140.0); k = k * k * (3f - 2f * k); }
            else { k = 1f - (float)((t - 140.0) / 420.0); k = k * k; }
            float sh = t > 140 ? 0.45f * KickAmp * k : 0f;
            KickCam.Position = GameplayCamera.Position + GameplayCamera.Direction * (0.8f * KickAmp * k);
            KickCam.Rotation = GameplayCamera.Rotation + new Vector3(Rf(-sh, sh), 0f, Rf(-sh, sh));
            KickCam.FieldOfView = GameplayCamera.FieldOfView - 5f * KickAmp * k;
            World.RenderingCamera = KickCam;
        }
        catch { }
    }

    // ---- رامب: بتطلع قدام مقدمة السيارة مباشرة (الدواليب بتدعس عليها وبتطير) ----
    class RampI { public Vector3 C, D; public float Len, Wid; public DateTime Until; }
    readonly List<RampI> RampsL = new List<RampI>();
    DateTime RampLaunchNext = DateTime.MinValue;

    bool Bounds(Model md, out Vector3 mn, out Vector3 mx)
    {
        mn = new Vector3(-2, -4, 0); mx = new Vector3(2, 4, 1);
        try
        {
            OutputArgument a = new OutputArgument(), b = new OutputArgument();
            Function.Call((Hash)0x03E8D3D5F549087AUL, md.Hash, a, b);
            mn = a.GetResult<Vector3>(); mx = b.GetResult<Vector3>();
            return true;
        }
        catch { return false; }
    }
    float RayZ(Vector3 from, Vector3 to)
    {
        try
        {
            OutputArgument oh = new OutputArgument(), oe = new OutputArgument(), on = new OutputArgument(), oent = new OutputArgument();
            int h = Function.Call<int>((Hash)0x377906D8A31E5586UL, from.X, from.Y, from.Z, to.X, to.Y, to.Z, 16, 0, 7);
            Function.Call<int>((Hash)0x3D87450E15D98694UL, h, oh, oe, on, oent);
            if (oh.GetResult<bool>()) return oe.GetResult<Vector3>().Z;
        }
        catch { }
        return float.NaN;
    }
    void MakeRamp(int ri, Dictionary<string, string> c)
    {
        Ped p = P; Vehicle v = p.IsInVehicle() ? p.CurrentVehicle : null;
        Entity b = v != null ? (Entity)v : (Entity)p;
        float hd = b.Heading, rad = hd * 3.14159265f / 180f;
        Vector3 dir = new Vector3(-(float)Math.Sin(rad), (float)Math.Cos(rad), 0f);
        float carHalf = 0.6f;
        if (v != null) { Vector3 vmn, vmx; if (Bounds(v.Model, out vmn, out vmx)) carHalf = (vmx.Y - vmn.Y) / 2f; else carHalf = 2.4f; }
        string[] ms = { "stt_prop_ramp_jump_s", "prop_mp_ramp_01", "stt_prop_ramp_jump_m", "prop_mp_ramp_03", "prop_jetski_ramp_01" };
        foreach (string m in ms)
        {
            Model md = new Model(m);
            if (!md.IsValid) continue;
            md.Request(3000);
            Vector3 mn, mx; Bounds(md, out mn, out mx);
            float dx = mx.X - mn.X, dy = mx.Y - mn.Y;
            bool ax = dx > dy; float len = Math.Max(dx, dy), wid = Math.Min(dx, dy);
            if (len > 18f || len < 2f) { md.MarkAsNoLongerNeeded(); continue; }
            Vector3 pos = b.Position + dir * (carHalf + 0.4f + len / 2f + ri * (len + 16f));
            pos.Z = World.GetGroundHeight(pos + new Vector3(0f, 0f, 3f));
            Prop r = World.CreateProp(md, pos, false, false);
            md.MarkAsNoLongerNeeded();
            if (r == null) continue;
            float baseH = hd + (ax ? 90f : 0f);
            r.Heading = baseH;
            r.IsPositionFrozen = true;
            Spawned(r, 3.2f);
            Script.Wait(60);
            Vector3 up = new Vector3(0f, 0f, 6f), dn = new Vector3(0f, 0f, 4f);
            Vector3 pa = pos - dir * (len * 0.38f), pb = pos + dir * (len * 0.38f);
            float za = RayZ(pa + up, pa - dn), zb = RayZ(pb + up, pb - dn);
            if (!float.IsNaN(za) && !float.IsNaN(zb) && za > zb + 0.25f) r.Heading = baseH + 180f;
            Track(r, 45, true);
            if (ri == 0 && c != null) Tag(r, c, 2f);
            RampI rp = new RampI(); rp.C = pos; rp.D = dir; rp.Len = len; rp.Wid = wid; rp.Until = DateTime.Now.AddSeconds(45);
            RampsL.Add(rp);
            return;
        }
    }

    // ---- كوكب بينزل ويخبط بالأرض ----
    class Plnt { public Vector3 Pos, Vel, Hit; public float Sz; public int Kind; }
    readonly List<Plnt> Planets = new List<Plnt>();
    void SpawnPlanet()
    {
        double an = R.NextDouble() * 6.283; float rd = Rf(70f, 150f);
        Vector3 hit = P.Position + new Vector3((float)Math.Cos(an) * rd, (float)Math.Sin(an) * rd, 0f);
        hit.Z = World.GetGroundHeight(hit + new Vector3(0f, 0f, 50f));
        Plnt q = new Plnt();
        q.Hit = hit; q.Sz = Rf(40f, 62f); q.Kind = R.Next(3);
        q.Pos = hit + new Vector3(Rf(-260f, -140f), Rf(-160f, 160f), 560f);
        q.Vel = (q.Hit - q.Pos) * (1f / 6.5f);
        Planets.Add(q);
        Sub("~r~PLANET INCOMING!");
    }
    void PlanetImpact(Plnt q)
    {
        Vector3 h = q.Hit;
        for (int k = 0; k < 16; k++)
        {
            double an = R.NextDouble() * 6.283; float rd = Rf(0f, 70f);
            Boom(h + new Vector3((float)Math.Cos(an) * rd, (float)Math.Sin(an) * rd, 1f), (k % 3 == 0) ? 4 : 6, 4f);
        }
        Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "LARGE_EXPLOSION_SHAKE", 4f);
        foreach (Vehicle x in World.GetNearbyVehicles(h, 280f))
        {
            if (!Ok(x)) continue;
            Vector3 d = x.Position - h; float L = d.Length(); if (L < 1f) L = 1f;
            float f = 55f * (1f - Math.Min(1f, L / 280f)) + 6f;
            x.Velocity = x.Velocity + new Vector3(d.X / L * f, d.Y / L * f, f * 0.55f);
        }
        int n = 0;
        foreach (Ped x in World.GetNearbyPeds(h, 280f))
        {
            if (!Ok(x) || n++ > 40) continue;
            Vector3 d = x.Position - h; float L = d.Length(); if (L < 1f) L = 1f;
            float f = 40f * (1f - Math.Min(1f, L / 280f)) + 5f;
            Function.Call(Hash.SET_PED_TO_RAGDOLL, x.Handle, 3000, 3000, 0, false, false, false);
            x.Velocity = new Vector3(d.X / L * f, d.Y / L * f, f * 0.5f);
        }
    }
    void PlanetsTick(float dt)
    {
        for (int i = Planets.Count - 1; i >= 0; i--)
        {
            Plnt q = Planets[i];
            q.Pos = q.Pos + q.Vel * dt;
            int r1 = 60, g1 = 130, b1 = 255;
            if (q.Kind == 1) { r1 = 255; g1 = 120; b1 = 40; }
            if (q.Kind == 2) { r1 = 200; g1 = 70; b1 = 50; }
            Function.Call(Hash.DRAW_MARKER, 28, q.Pos.X, q.Pos.Y, q.Pos.Z, 0f, 0f, 0f, 0f, 0f, 0f, q.Sz * 1.35f, q.Sz * 1.35f, q.Sz * 1.35f, 255, 140, 30, 60, false, false, 2, false, 0, 0, false);
            Function.Call(Hash.DRAW_MARKER, 28, q.Pos.X, q.Pos.Y, q.Pos.Z, 0f, 0f, 0f, 0f, 0f, 0f, q.Sz, q.Sz, q.Sz, r1, g1, b1, 255, false, false, 2, false, 0, 0, false);
            Function.Call(Hash.DRAW_MARKER, 28, q.Pos.X + q.Sz * 0.12f, q.Pos.Y, q.Pos.Z + q.Sz * 0.1f, 0f, 0f, 0f, 0f, 0f, 0f, q.Sz * 0.86f, q.Sz * 0.86f, q.Sz * 0.86f, r1 / 2, g1 / 2, b1 / 2, 150, false, false, 2, false, 0, 0, false);
            if (q.Kind == 1) Function.Call(Hash.DRAW_MARKER, 25, q.Pos.X, q.Pos.Y, q.Pos.Z, 0f, 0f, 0f, 70f, 0f, 20f, q.Sz * 2.4f, q.Sz * 2.4f, 2f, 255, 220, 150, 200, false, false, 2, false, 0, 0, false);
            Function.Call((Hash)0xF2A1B2771A01DBD4UL, q.Pos.X, q.Pos.Y, q.Pos.Z - q.Sz * 0.3f, 255, 150, 60, 500f, 25f);
            if (q.Pos.Z - q.Hit.Z <= q.Sz * 0.5f) { PlanetImpact(q); Planets.RemoveAt(i); }
        }
    }

    // ---- الفضائي: سلاحه بيعمل موجة بقوس قدامه بتدفش كل شي ----
    class APulse { public Vector3 O, F; public DateTime T0; }
    readonly List<APulse> APulses = new List<APulse>();
    readonly Dictionary<int, DateTime> AlNext = new Dictionary<int, DateTime>();
    bool ArcPush(Entity e, Vector3 o, Vector3 f, float rng, float power, float up)
    {
        Vector3 d = e.Position - o; d.Z = 0f;
        float L = d.Length(); if (L < 1f || L > rng) return false;
        float fl = f.Length(); if (fl < 0.01f) return false;
        if (Vector3.Dot(d, f) / (L * fl) < 0.5f) return false;
        float s = power * (1.2f - L / rng);
        e.Velocity = e.Velocity + new Vector3(d.X / L * s, d.Y / L * s, up);
        return true;
    }
    void AlienArc(Ped al)
    {
        DateTime now = DateTime.Now; DateTime nx;
        if (AlNext.TryGetValue(al.Handle, out nx) && now < nx) return;
        AlNext[al.Handle] = now.AddMilliseconds(700);
        Vector3 o = al.Position + new Vector3(0f, 0f, 0.9f), f = al.ForwardVector; f.Z = 0f;
        APulse ap = new APulse(); ap.O = o; ap.F = f; ap.T0 = now; APulses.Add(ap);
        foreach (Vehicle x in World.GetNearbyVehicles(o, 40f)) { if (Ok(x)) ArcPush(x, o, f, 40f, 17f, 5f); }
        foreach (Ped x in World.GetNearbyPeds(o, 40f))
        {
            if (!Ok(x) || x == al) continue;
            if (ArcPush(x, o, f, 40f, 14f, 3f)) Function.Call(Hash.SET_PED_TO_RAGDOLL, x.Handle, 1600, 1600, 0, false, false, false);
        }
    }
    void AlienDraw()
    {
        DateTime now = DateTime.Now;
        for (int i = APulses.Count - 1; i >= 0; i--)
        {
            APulse ap = APulses[i];
            float age = (float)(now - ap.T0).TotalSeconds;
            if (age > 0.55f) { APulses.RemoveAt(i); continue; }
            float rr = 2f + age * 70f; int al = (int)(220 * (1f - age / 0.55f));
            for (int j = -5; j <= 5; j++)
            {
                float a = j * 0.15f, ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                Vector3 pt = ap.O + new Vector3(ap.F.X * ca - ap.F.Y * sa, ap.F.X * sa + ap.F.Y * ca, 0f) * rr;
                Function.Call(Hash.DRAW_MARKER, 28, pt.X, pt.Y, pt.Z, 0f, 0f, 0f, 0f, 0f, 0f, 2.6f, 2.6f, 2.6f, 80, 255, 160, al, false, false, 2, false, 0, 0, false);
            }
        }
    }

    // ---- زومبي: بيمشي متعثر وبيلحقك ----
    readonly List<Ped> Zombies = new List<Ped>();
    readonly Dictionary<int, DateTime> ZBite = new Dictionary<int, DateTime>();
    Ped ZombieOne()
    {
        double an = R.NextDouble() * 6.283; float rd = Rf(20f, 32f);
        Vector3 pos = P.Position + new Vector3((float)Math.Cos(an) * rd, (float)Math.Sin(an) * rd, 0.6f);
        Model md = new Model("u_m_y_zombie_01");
        if (!md.IsValid) { Sub("~r~Zombie model not found"); return null; }
        md.Request(4000);
        Ped z = World.CreatePed(md, pos);
        md.MarkAsNoLongerNeeded();
        if (z == null) return null;
        Keep(z);
        Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, z.Handle, true);
        string cs = "move_m@drunk@verydrunk";
        Function.Call(Hash.REQUEST_ANIM_SET, cs);
        for (int w = 0; w < 40 && !Function.Call<bool>(Hash.HAS_ANIM_SET_LOADED, cs); w++) Script.Wait(10);
        Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, z.Handle, cs, 0.4f);
        Function.Call(Hash.SET_PED_MOVE_RATE_OVERRIDE, z.Handle, 0.85f);
        z.Health = 250;
        Track(z, 100, false); Spawned(z, 2.4f); Zombies.Add(z);
        Function.Call(Hash.TASK_GO_TO_ENTITY, z.Handle, P.Handle, -1, 2.0f, 1.0f, 0f, 0);
        return z;
    }
    void SpawnZombies(Dictionary<string, string> c, int n)
    {
        Rep(n, 4, 4, 450, delegate(int k) { Ped z = ZombieOne(); if (z != null && k == 0) Tag(z, c, 1.2f); });
    }
    void ZombiesTick(Ped p, Vehicle v, DateTime now)
    {
        if (Fr % 12 != 0) return;
        for (int zi = Zombies.Count - 1; zi >= 0; zi--)
        {
            Ped z = Zombies[zi];
            if (!Ok(z) || z.IsDead) { Zombies.RemoveAt(zi); continue; }
            float zd = z.Position.DistanceTo(p.Position);
            if (Fr % 96 == 0 && zd > 2.2f) Function.Call(Hash.TASK_GO_TO_ENTITY, z.Handle, p.Handle, -1, 2.0f, 1.0f, 0f, 0);
            DateTime zb;
            if (zd < 2.1f && (!ZBite.TryGetValue(z.Handle, out zb) || now > zb))
            {
                ZBite[z.Handle] = now.AddMilliseconds(1300);
                p.Health = Math.Max(p.Health - 12, Math.Min(p.Health, 101));
                if (v == null) Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, 700, 700, 0, false, false, false);
                Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "HAND_SHAKE", 0.7f);
            }
        }
    }

    void StackBoost(string key, int ms, float baseM, int n)
    {
        DateTime now = DateTime.Now; int lvl = 0;
        if (Fx.ContainsKey(key)) BoostLvl.TryGetValue(key, out lvl);
        bool running = Fx.ContainsKey(key) || BoostAmt > 0.1f;
        lvl = Math.Min(6, lvl + n); BoostLvl[key] = lvl;
        DateTime end = Fx.ContainsKey(key) ? Fx[key] : now;
        if (end < now) end = now;
        end = end.AddMilliseconds(ms * Math.Min(n, 20));
        if (end > now.AddSeconds(45)) end = now.AddSeconds(45);
        Fx[key] = end;
        // الدفشة (الكاميرا/النطة) بس أول مرة، حتى ما يقطّع مع كل هدية
        if (!running) TurboKick(baseM * (1f + 0.35f * (lvl - 1)));
    }
    float LvlM(string k) { int l; if (!BoostLvl.TryGetValue(k, out l)) l = 1; return 1f + 0.35f * (l - 1); }

    // ---------------- تخريبات إضافية: ليزر / سوبرمان / مسدس الجاذبية / كونغ / مهاجمين ----------------
    Entity GravE; bool MtGps = true;
    void Atk(string weapon, string model, Dictionary<string, string> c, float r) { Many(new string[] { model }, weapon, N(c, 1), r, c, true); }
    void PigOne(Vector3 pos)
    {
        Model md = new Model("a_c_pig"); if (!md.IsValid) return;
        md.Request(3000);
        Ped pg = World.CreatePed(md, pos); md.MarkAsNoLongerNeeded();
        if (pg == null) return;
        Track(pg, 60, true); Spawned(pg, 1.6f);
    }
    void AtkClear(bool pigs)
    {
        int n = 0;
        foreach (Ped x in World.GetNearbyPeds(P.Position, 150f))
        {
            if (x == P || !Ok(x) || x.IsDead || n >= 40) continue;
            if (!Function.Call<bool>(Hash.IS_PED_IN_COMBAT, x.Handle, P.Handle)) continue;
            Vector3 ps = x.Position; x.Delete(); n++;
            if (pigs) PigOne(ps);
        }
        Sub(pigs ? "~y~Attackers turned into pigs" : "~y~Attackers removed");
    }
    bool InBeam(Vector3 a, Vector3 dir, Vector3 q, float w)
    {
        float t = Vector3.Dot(q - a, dir); if (t < 2f || t > 130f) return false;
        return (a + dir * t).DistanceTo(q) < w;
    }
    bool Ctl(int id) { return Function.Call<bool>(Hash.IS_CONTROL_PRESSED, 0, id); }
    void NewFxTick(Ped p, Vehicle v, DateTime now)
    {
        if (!Fx.ContainsKey("laser") && !Fx.ContainsKey("superman") && !Fx.ContainsKey("gravgun") && !Fx.ContainsKey("kong")) return;
        Vector3 cam = Function.Call<Vector3>(Hash.GET_GAMEPLAY_CAM_COORD);
        Vector3 rot = Function.Call<Vector3>(Hash.GET_GAMEPLAY_CAM_ROT, 2);
        float rx = rot.X * 0.0174533f, rz = rot.Z * 0.0174533f;
        Vector3 dir = new Vector3(-(float)Math.Sin(rz) * (float)Math.Cos(rx), (float)Math.Cos(rz) * (float)Math.Cos(rx), (float)Math.Sin(rx));
        if (Fx.ContainsKey("laser") && Ctl(24))
        {
            Vector3 from = Function.Call<Vector3>(Hash.GET_PED_BONE_COORDS, p.Handle, 31086, 0f, 0f, 0f);
            Vector3 to = from + dir * 90f;
            Function.Call(Hash.DRAW_LINE, from.X, from.Y, from.Z, to.X, to.Y, to.Z, 255, 20, 20, 255);
            if (Fr % 6 == 0)
            {
                int k = 0;
                foreach (Vehicle x in World.GetNearbyVehicles(p.Position, 130f)) { if (x == v || !Ok(x) || k >= 6) continue; if (InBeam(cam, dir, x.Position, 3.5f)) { Boom(x.Position, 1, 0.8f); k++; } }
                foreach (Ped x in World.GetNearbyPeds(p.Position, 130f)) { if (x == p || !Ok(x) || x.IsDead || k >= 6) continue; if (InBeam(cam, dir, x.Position, 2f)) { Boom(x.Position, 1, 0.6f); k++; } }
                if (k == 0) Boom(from + dir * 45f, 1, 0.7f);
            }
        }
        if (Fx.ContainsKey("superman") && !p.IsInVehicle())
        {
            float sp = Ctl(21) ? 70f : (Ctl(32) ? 28f : 0f);
            float up = Ctl(22) ? 14f : (Ctl(36) ? -14f : 0f);
            p.Heading = rot.Z;
            p.Velocity = dir * sp + new Vector3(0f, 0f, up);
        }
        if (Fx.ContainsKey("gravgun"))
        {
            bool aim = Ctl(25), atk = Ctl(24);
            if (GravE != null && !Ok(GravE)) GravE = null;
            if (aim && GravE == null)
            {
                Entity best = null; float bd = 60f;
                foreach (Vehicle x in World.GetNearbyVehicles(p.Position, 60f)) { if (x == v || !Ok(x)) continue; if (InBeam(cam, dir, x.Position, 5f)) { float dd = x.Position.DistanceTo(p.Position); if (dd < bd) { bd = dd; best = x; } } }
                foreach (Ped x in World.GetNearbyPeds(p.Position, 60f)) { if (x == p || !Ok(x)) continue; if (InBeam(cam, dir, x.Position, 3f)) { float dd = x.Position.DistanceTo(p.Position); if (dd < bd) { bd = dd; best = x; } } }
                GravE = best;
            }
            if (GravE != null)
            {
                if (GravE is Ped) Function.Call(Hash.SET_PED_TO_RAGDOLL, GravE.Handle, 1000, 1000, 0, false, false, false);
                if (atk) { GravE.Velocity = dir * 80f; GravE = null; }
                else if (aim) { Vector3 tg = cam + dir * 9f; GravE.Velocity = (tg - GravE.Position) * 6f; }
                else GravE = null;
            }
        }
        if (Fx.ContainsKey("kong"))
        {
            Function.Call(Hash.SET_SUPER_JUMP_THIS_FRAME, Function.Call<int>(Hash.PLAYER_ID));
            if (Ctl(24) && Fr % 12 == 0)
            {
                Vector3 at = p.Position + dir * 6f;
                foreach (Vehicle x in World.GetNearbyVehicles(at, 14f)) { if (x == v || !Ok(x)) continue; x.Velocity = x.Velocity + dir * 28f + new Vector3(0f, 0f, 7f); }
                foreach (Ped x in World.GetNearbyPeds(at, 12f)) { if (x == p || !Ok(x)) continue; Function.Call(Hash.SET_PED_TO_RAGDOLL, x.Handle, 1500, 1500, 0, false, false, false); x.Velocity = dir * 22f + new Vector3(0f, 0f, 6f); }
            }
        }
    }

    // ---------------- تنفيذ الأوامر ----------------
    // ===== New sabotages (fx_) =====
    class Tfx { public DateTime Until; public Action Run, End; }
    readonly Dictionary<string, Tfx> Fxs = new Dictionary<string, Tfx>();
    readonly Random Rn = new Random();
    void Timed(string k, int secs, Action run, Action end)
    {
        Tfx t; if (!Fxs.TryGetValue(k, out t)) { t = new Tfx(); t.Until = DateTime.Now; Fxs[k] = t; }
        t.Until = t.Until.AddSeconds(secs); t.Run = run; t.End = end;
    }
    void FxTick()
    {
        foreach (var k in new List<string>(Fxs.Keys))
        {
            Tfx t = Fxs[k];
            try
            {
                if (DateTime.Now >= t.Until) { Fxs.Remove(k); if (t.End != null) t.End(); }
                else if (t.Run != null) t.Run();
            }
            catch { Fxs.Remove(k); }
        }
    }
    Vehicle[] Vs() { return World.GetNearbyVehicles(P.Position, 80f); }
    Ped[] Ps() { return Array.FindAll(World.GetNearbyPeds(P.Position, 60f), x => x != P); }
    void Fly(Entity e, float up) { e.Velocity = new Vector3(e.Velocity.X, e.Velocity.Y, up); }
    void Rag(Ped x) { Function.Call(Hash.SET_PED_TO_RAGDOLL, x.Handle, 3000, 3000, 0, false, false, false); }
    void Clock(int h) { Function.Call(Hash.SET_CLOCK_TIME, h, 0, 0); }
    void Wx(string w) { Function.Call(Hash.SET_WEATHER_TYPE_NOW_PERSIST, w); }
    void Tp(float x, float y, float z) { Entity e = P.IsInVehicle() ? (Entity)P.CurrentVehicle : P; e.Position = new Vector3(x, y, z); }
    void Paint(VehicleColor col) { foreach (var x in Vs()) { x.Mods.PrimaryColor = col; x.Mods.SecondaryColor = col; } }
    void Grip(bool on) { foreach (var x in Vs()) Function.Call(Hash.SET_VEHICLE_REDUCE_GRIP, x.Handle, on); }
    void Arm(WeaponHash w) { P.Weapons.Give(w, 200, true, true); foreach (var x in Ps()) x.Weapons.Give(w, 200, true, true); }
    void Give(string name, float up = 1f)
    {
        var m = new Model(name); if (!m.Request(2000)) return;
        var n = World.CreateVehicle(m, P.Position + P.ForwardVector * 6f + new Vector3(0, 0, up), P.Heading);
        m.MarkAsNoLongerNeeded(); if (n != null && up <= 1f) P.SetIntoVehicle(n, VehicleSeat.Driver);
    }
    void Pet(string name)
    {
        var m = new Model(name); if (!m.Request(2000)) return;
        var d = World.CreatePed(m, P.Position + P.ForwardVector * 2f); m.MarkAsNoLongerNeeded(); if (d == null) return;
        Function.Call(Hash.SET_PED_AS_GROUP_MEMBER, d.Handle, Function.Call<int>(Hash.GET_PED_GROUP_INDEX, P.Handle));
    }
    // ===== تخريبات جديدة =====
    Vector3 Near(float r, float up) { return P.Position + new Vector3((float)(Rn.NextDouble()*2-1)*r, (float)(Rn.NextDouble()*2-1)*r, up); }
    Entity Me() { Ped p = P; return p.IsInVehicle() ? (Entity)p.CurrentVehicle : p; }
    Ped[] Peds() { return World.GetNearbyPeds(P, 40f); }
    void Rep(int n, int ms, Action a) { if (n <= 0) return; a(); After(ms, () => Rep(n - 1, ms, a)); }
    bool Load(Model m) { return m.IsValid && m.Request(3000); }
    Vehicle Veh(string n, Vector3 at) { Model m = new Model(n); if (!Load(m)) return null; Vehicle x = World.CreateVehicle(m, at, P.Heading); m.MarkAsNoLongerNeeded(); if (x != null) x.MarkAsNoLongerNeeded(); return x; }
    Ped Npc(string n, Vector3 at) { Model m = new Model(n); if (!Load(m)) return null; Ped x = World.CreatePed(m, at); m.MarkAsNoLongerNeeded(); if (x != null) x.MarkAsNoLongerNeeded(); return x; }
    void Obj(string n, Vector3 at) { Model m = new Model(n); if (!Load(m)) return; Prop x = World.CreateProp(m, at, true, false); m.MarkAsNoLongerNeeded(); if (x == null) return; Function.Call(Hash.ACTIVATE_PHYSICS, x.Handle); After(30000, () => { if (x.Exists()) x.Delete(); }); }
    void Car(string n) { Ped p = P; Vehicle x = Veh(n, p.Position + p.ForwardVector * 6f + new Vector3(0, 0, 1f)); if (x != null) p.SetIntoVehicle(x, VehicleSeat.Driver); }
    void Swap(string n) { Ped p = P; Vehicle old = p.IsInVehicle() ? p.CurrentVehicle : null; Vector3 vel = Me().Velocity; Car(n); if (old != null && p.CurrentVehicle != old) { old.Delete(); if (p.CurrentVehicle != null) p.CurrentVehicle.Velocity = vel; } }
    void Hit(string n, float sp) { Ped p = P; Vector3 d = p.ForwardVector; Vehicle x = Veh(n, p.Position + d * 30f + new Vector3(0, 0, 1f)); if (x == null) return; x.Heading = p.Heading + 180f; x.ForwardSpeed = sp; }
    void Pal(Ped x) { if (x == null) return; x.RelationshipGroup = P.RelationshipGroup; x.Task.FollowToOffsetFromEntity(P, new Vector3(1f, -2f, 0f), 3f); }
    void Mob(string model, int count, WeaponHash w, int hp = 250)
    {
        for (int i = 0; i < count; i++) { Ped x = Npc(model, Near(8f, 0.5f)); if (x == null) continue; x.MaxHealth = hp; x.Health = hp; if (w != WeaponHash.Unarmed) x.Weapons.Give(w, 500, true, true); x.Task.FightAgainst(P); }
    }
    bool More(string a, Dictionary<string, string> c)
    {
        Ped p = P; Vehicle v = p.IsInVehicle() ? p.CurrentVehicle : null;
        switch (a)
        {
            case "nx_rc": { Car("rcbandito"); break; }
            case "nx_trucked": { Hit("phantom",35f); break; }
            case "nx_trucked2": { for(int i=0;i<3;i++) After(i*700,()=>Hit("hauler",45f)); break; }
            case "nx_scramjet": { Car("scramjet"); break; }
            case "nx_vigil": { Car("vigilante"); break; }
            case "nx_sub": { Car("submersible"); break; }
            case "nx_car": { Car("zentorno"); break; }
            case "nx_boat": { Car("speeder"); break; }
            case "nx_plane": { Car("luxor"); break; }
            case "nx_moto": { Swap("bati"); break; }
            case "nx_sboat": { Swap("jetmax"); break; }
            case "nx_splane": { Swap("duster"); break; }
            case "nx_sheli": { Swap("frogger"); break; }
            case "nx_swap": { Swap(new[]{"adder","bus","faggio","rhino","taco","tractor2","caddy"}[Rn.Next(7)]); break; }
            case "nx_helis": { for(int i=0;i<4;i++) Veh("buzzard",Near(25f,30f+i*5)); break; }
            case "nx_monkey": { Mob("a_c_chimp",5,WeaponHash.APPistol); break; }
            case "nx_clown": { Mob("s_m_y_clown_01",4,WeaponHash.Bat); break; }
            case "nx_alien": { Mob("s_m_m_movalien_01",4,WeaponHash.APPistol); break; }
            case "nx_rpg": { Mob("g_m_y_lost_01",2,WeaponHash.RPG); break; }
            case "nx_mg": { Mob("g_m_y_ballasout_01",3,WeaponHash.MG); break; }
            case "nx_melee": { Mob("g_m_y_mexgoon_01",5,WeaponHash.Bat); break; }
            case "nx_beast": { Mob("ig_orleans",1,WeaponHash.Unarmed,2000); break; }
            case "nx_monster": { Mob("u_m_y_zombie_01",6,WeaponHash.Unarmed,600); break; }
            case "nx_blade": { Mob("s_m_m_movalien_01",1,WeaponHash.Knife,1500); break; }
            case "nx_fighter": { Mob("u_m_y_juggernaut_01",1,WeaponHash.Unarmed,1500); break; }
            case "nx_animal": { Mob("a_c_mtlion",3,WeaponHash.Unarmed); break; }
            case "nx_pigs": { Mob("a_c_pig",6,WeaponHash.Unarmed); break; }
            case "nx_rabbits": { for(int i=0;i<12;i++) Npc("a_c_rabbit_01",Near(6f,0)); break; }
            case "nx_rabbit": { Pal(Npc("a_c_rabbit_01",Near(2f,0))); break; }
            case "nx_army": { for(int i=0;i<6;i++){ Ped k=Function.Call<Ped>(Hash.CLONE_PED, p.Handle, false, false, true); if(k!=null){ k.Position=Near(4f,0); k.Weapons.Give(WeaponHash.CarbineRifle,500,true,true); Pal(k);} } break; }
            case "nx_men": { for(int i=0;i<15;i++) After(i*250,()=>Npc("a_m_y_beach_01",Near(10f,40f))); break; }
            case "nx_vrain": { for(int i=0;i<12;i++) After(i*400,()=>Veh("blista",Near(15f,35f))); break; }
            case "nx_cola": { for(int i=0;i<30;i++) After(i*120,()=>Obj("prop_ecola_can",Near(8f,20f))); break; }
            case "nx_ball": { Obj("prop_juicestand",Near(3f,12f)); break; }
            case "nx_tnt": { for(int i=0;i<4;i++){ Vector3 q=Near(6f,0); Obj("prop_gas_tank_01a",q); After(3000+i*300,()=>Boom(q,2,2f)); } break; }
            case "nx_cover": { for(int i=-2;i<=2;i++) Obj("prop_mp_barrier_02b",p.Position+p.ForwardVector*8f+p.RightVector*(i*2f)); break; }
            case "nx_tremor": { Rep(20,300,()=>{ foreach(var x in Vs()) Fly(x,4f); Function.Call(Hash.SHAKE_GAMEPLAY_CAM,"SMALL_EXPLOSION_SHAKE",0.3f); }); break; }
            case "nx_lava": { Rep(20,500,()=>Boom(Near(9f,-1f),3,1f)); break; }
            case "nx_bpeds": { Rep(12,800,()=>{ foreach(var x in Peds()) Fly(x,9f); }); break; }
            case "nx_bplayer": { Rep(10,900,()=>Fly(Me(),10f)); break; }
            case "nx_fling": { foreach(var x in Peds()){ x.Ragdoll(3000); Fly(x,35f); } break; }
            case "nx_slap": { p.Ragdoll(3000); p.Velocity=p.RightVector*18f+new Vector3(0,0,6f); break; }
            case "nx_air": { Fly(Me(),40f); After(1500,()=>Boom(Me().Position,2,1f)); break; }
            case "nx_turb": { Rep(16,500,()=>Me().Velocity+=new Vector3(Rn.Next(-6,7),Rn.Next(-6,7),Rn.Next(-3,6))); break; }
            case "nx_speed": { Me().Velocity=Me().ForwardVector*60f; break; }
            case "nx_horn": { Rep(150,100,()=>{ if(v!=null && Game.IsControlPressed(GTA.Control.VehicleHorn)) v.ForwardSpeed=60f; }); break; }
            case "nx_jump": { Rep(2000,10,()=>Game.Player.SetSuperJumpThisFrame()); break; }
            case "nx_heal": { p.Health=p.MaxHealth; p.Armor=100; break; }
            case "nx_hurt": { p.Health=Math.Max(101,p.Health-50); break; }
            case "nx_rhealth": { p.Health=Rn.Next(110,p.MaxHealth+1); break; }
            case "nx_healfoe": { foreach(var x in Peds()) x.Health=x.MaxHealth; break; }
            case "nx_guns": { foreach(WeaponHash w in Enum.GetValues(typeof(WeaponHash))) p.Weapons.Give(w,250,false,true); break; }
            case "nx_noguns": { p.Weapons.RemoveAll(); break; }
            case "nx_water": { p.Weapons.Give(WeaponHash.FireExtinguisher,2000,true,true); break; }
            case "nx_flare": { p.Weapons.Give(WeaponHash.FlareGun,20,true,true); break; }
            case "nx_wet": { Wx("THUNDER"); break; }
            case "nx_party": { Rep(15,300,()=>World.AddExplosion(Near(12f,15f),(ExplosionType)38,1f,0f)); break; }
            case "nx_stage": { Rep(400,30,()=>World.DrawLightWithRange(Near(4f,3f),Color.FromArgb(Rn.Next(256),Rn.Next(256),Rn.Next(256)),10f,8f)); break; }
            case "nx_blueworld": { Function.Call(Hash.SET_TIMECYCLE_MODIFIER,"CAMERA_secuirity"); After(20000,()=>Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER)); break; }
            case "nx_arrest": { Game.Player.WantedLevel=2; Mob("s_m_y_cop_01",3,WeaponHash.StunGun); break; }
            case "nx_fuel": { Rep(40,250,()=>Obj("prop_cash_pile_01",Me().Position-Me().ForwardVector*3f+new Vector3(0,0,1f))); break; }
            default: return false;
        }
        return true;
    }

    bool NewFx(string a, Dictionary<string, string> c)
    {
        Ped p = P; Vehicle v = p.IsInVehicle() ? p.CurrentVehicle : null;
        int s = T(c, 20) * Math.Min(N(c, 1), 20);
        switch (a)
        {
            case "fx_boomcars": { foreach(var x in Vs()) if(x!=v) x.Explode(); break; }
            case "fx_launch": { Fly(v!=null?(Entity)v:p,45f); break; }
            case "fx_launchcars": { foreach(var x in Vs()) Fly(x,30f); break; }
            case "fx_killengines": { foreach(var x in Vs()) x.EngineHealth=0f; break; }
            case "fx_morning": { Clock(7); break; }
            case "fx_evening": { Clock(19); break; }
            case "fx_sunny": { Wx("EXTRASUNNY"); break; }
            case "fx_foggy": { Wx("FOGGY"); break; }
            case "fx_clear": { Wx("CLEAR"); break; }
            case "fx_snowy": { Wx("XMAS"); break; }
            case "fx_tp_airport": { Tp(-1034f,-2733f,20f); break; }
            case "fx_tp_maze": { Tp(-75f,-819f,327f); break; }
            case "fx_tp_heaven": { p.Weapons.Give(WeaponHash.Parachute,1,true,true);Tp(p.Position.X,p.Position.Y,900f); break; }
            case "fx_tp_chiliad": { Tp(501f,5604f,798f); break; }
            case "fx_closestcar": { var cv=World.GetClosestVehicle(p.Position,60f); if(cv!=null) p.SetIntoVehicle(cv,VehicleSeat.Driver); break; }
            case "fx_allexit": { foreach(var x in Ps()) if(x.IsInVehicle()) x.Task.LeaveVehicle(); if(v!=null) p.Task.LeaveVehicle(); break; }
            case "fx_slowmo2": { Timed(a,s,()=>Game.TimeScale=0.2f,()=>Game.TimeScale=1f); break; }
            case "fx_slowmo5": { Timed(a,s,()=>Game.TimeScale=0.5f,()=>Game.TimeScale=1f); break; }
            case "fx_riot": { Timed(a,s,()=>{if(Fr%60==0) foreach(var x in Ps()){Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES,x.Handle,46,true);x.Weapons.Give(WeaponHash.Bat,1,true,true);Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED,x.Handle,60f,0);}},null); break; }
            case "fx_red": { Paint(VehicleColor.MetallicTorinoRed); break; }
            case "fx_blue": { Paint(VehicleColor.MetallicUltraBlue); break; }
            case "fx_green": { Paint(VehicleColor.MetallicGreen); break; }
            case "fx_slippery": { Timed(a,s,()=>Grip(true),()=>Grip(false)); break; }
            case "fx_floatcars": { Timed(a,s,()=>{foreach(var x in Vs()) x.ApplyForce(new Vector3(0,0,0.2f));},null); break; }
            case "fx_god": { Timed(a,s,()=>P.IsInvincible=true,()=>P.IsInvincible=false); break; }
            case "fx_adder": { Give("adder"); break; }
            case "fx_dump": { Give("dump"); break; }
            case "fx_monster": { Give("monster"); break; }
            case "fx_bmx": { Give("bmx"); break; }
            case "fx_blimp": { Give("blimp",60f); break; }
            case "fx_buzzard": { Give("buzzard2"); break; }
            case "fx_faggio": { Give("faggio"); break; }
            case "fx_notraffic": { Timed(a,s,()=>{Function.Call(Hash.SET_VEHICLE_DENSITY_MULTIPLIER_THIS_FRAME,0f);Function.Call(Hash.SET_RANDOM_VEHICLE_DENSITY_MULTIPLIER_THIS_FRAME,0f);},null); break; }
            case "fx_ghosts": { Timed(a,s,()=>{foreach(var x in Ps()) x.Opacity=70;},()=>{foreach(var x in Ps()) x.ResetOpacity();}); break; }
            case "fx_invcars": { Timed(a,s,()=>{foreach(var x in Vs()) x.IsVisible=false;},()=>{foreach(var x in World.GetAllVehicles()) x.IsVisible=true;}); break; }
            case "fx_noradar": { Timed(a,s,()=>Function.Call(Hash.DISPLAY_RADAR,false),()=>Function.Call(Hash.DISPLAY_RADAR,true)); break; }
            case "fx_nohud": { Timed(a,s,()=>Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME),null); break; }
            case "fx_superrun": { Timed(a,s,()=>{Function.Call(Hash.SET_RUN_SPRINT_MULTIPLIER_FOR_PLAYER,Game.Player.Handle,1.49f);Function.Call(Hash.SET_SUPER_JUMP_THIS_FRAME,Game.Player.Handle);},()=>Function.Call(Hash.SET_RUN_SPRINT_MULTIPLIER_FOR_PLAYER,Game.Player.Handle,1f)); break; }
            case "fx_ragall": { foreach(var x in Ps()) Rag(x); Rag(p); break; }
            case "fx_blindpeds": { Timed(a,s,()=>{foreach(var x in Ps()) Function.Call(Hash.SET_PED_SEEING_RANGE,x.Handle,0f);},null); break; }
            case "fx_moongrav": { Timed(a,s,()=>Function.Call(Hash.SET_GRAVITY_LEVEL,2),()=>Function.Call(Hash.SET_GRAVITY_LEVEL,0)); break; }
            case "fx_heavygrav": { Timed(a,s,()=>{foreach(var x in Vs()) x.ApplyForce(new Vector3(0,0,-1.5f));},null); break; }
            case "fx_repairall": { foreach(var x in Vs()) x.Repair(); break; }
            case "fx_poptires": { foreach(var x in Vs()) for(int i=0;i<8;i++) Function.Call(Hash.SET_VEHICLE_TYRE_BURST,x.Handle,i,true,1000f); break; }
            case "fx_fleeing": { foreach(var x in Ps()) x.Task.FleeFrom(p); break; }
            case "fx_breakdoors": { foreach(var x in Vs()) for(int i=0;i<6;i++) Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN,x.Handle,i,false); break; }
            case "fx_blackout": { Timed(a,s,()=>Function.Call(Hash.SET_ARTIFICIAL_LIGHTS_STATE,true),()=>Function.Call(Hash.SET_ARTIFICIAL_LIGHTS_STATE,false)); break; }
            case "fx_autopilot": { if(v!=null){p.Task.CruiseWithVehicle(v,30f);Timed(a,s,null,()=>P.Task.ClearAll());} break; }
            case "fx_all_rpg": { Arm(WeaponHash.RPG); break; }
            case "fx_all_stun": { Arm(WeaponHash.StunGun); break; }
            case "fx_all_minigun": { Arm(WeaponHash.Minigun); break; }
            case "fx_all_random": { var w=new[]{WeaponHash.Pistol,WeaponHash.AssaultRifle,WeaponHash.PumpShotgun,WeaponHash.GrenadeLauncher};Arm(w[Rn.Next(w.Length)]); break; }
            case "fx_all_rail": { Arm(WeaponHash.Railgun); break; }
            case "fx_all_axe": { Arm(WeaponHash.BattleAxe); break; }
            case "fx_nosprint": { Timed(a,s,()=>{Game.DisableControlThisFrame(GTA.Control.Sprint);Game.DisableControlThisFrame(GTA.Control.Jump);},null); break; }
            case "fx_allgod": { Timed(a,s,()=>{P.IsInvincible=true;foreach(var x in Ps()) x.IsInvincible=true;},()=>{P.IsInvincible=false;foreach(var x in Ps()) x.IsInvincible=false;}); break; }
            case "fx_jumpycars": { Timed(a,s,()=>{if(Fr%45==0) foreach(var x in Vs()) Fly(x,6f);},null); break; }
            case "fx_honk": { Timed(a,s,()=>{if(Fr%40==0) foreach(var x in Vs()) x.SoundHorn(500);},null); break; }
            case "fx_tp_way": { if(Game.IsWaypointActive){var w=World.WaypointPosition;Tp(w.X,w.Y,World.GetGroundHeight(new Vector2(w.X,w.Y))+2f);} break; }
            case "fx_nightvision": { Timed(a,s,()=>Function.Call(Hash.SET_NIGHTVISION,true),()=>Function.Call(Hash.SET_NIGHTVISION,false)); break; }
            case "fx_heatvision": { Timed(a,s,()=>Function.Call(Hash.SET_SEETHROUGH,true),()=>Function.Call(Hash.SET_SEETHROUGH,false)); break; }
            case "fx_moneyrain": { Timed(a,s,()=>{if(Fr%10==0) World.CreateAmbientPickup(PickupType.MoneyCase,P.Position+new Vector3(Rn.Next(-6,7),Rn.Next(-6,7),10f),new Model("prop_cash_case_01"),100);},null); break; }
            case "fx_dog": { Pet("a_c_rottweiler"); break; }
            case "fx_chimp": { Pet("a_c_chimp"); break; }
            case "fx_boompeds": { foreach(var x in Ps()) World.AddExplosion(x.Position,ExplosionType.Grenade,1f,0.3f); break; }
            case "fx_killpeds": { foreach(var x in Ps()) x.Kill(); break; }
            case "fx_alarms": { foreach(var x in Vs()){x.IsAlarmSet=true;Function.Call(Hash.START_VEHICLE_ALARM,x.Handle);} break; }
            case "fx_flycars": { Timed(a,s,()=>{foreach(var x in Vs()) x.ApplyForce(new Vector3(0,0,0.35f));},null); break; }
            case "fx_flipcars": { foreach(var x in Vs()) x.Rotation=new Vector3(0,180f,x.Heading); break; }
            case "fx_launchpeds": { foreach(var x in Ps()){Rag(x);Fly(x,25f);} break; }
            case "fx_clone": { Function.Call<Ped>(Hash.CLONE_PED, p.Handle, false, false, true); break; }
            case "fx_onebullet": { Timed(a,s,()=>{var w=P.Weapons.Current;if(w!=null&&w.AmmoInClip>1) w.AmmoInClip=1;},null); break; }
            case "fx_fireworks": { for(int i=0;i<12;i++) After(i*300,()=>World.AddExplosion(P.Position+new Vector3(Rn.Next(-15,16),Rn.Next(-15,16),18f),(ExplosionType)38,1f,0f)); break; }
            default: return More(a, c);
        }
        return true;
    }

    void Run(Dictionary<string, string> c)
    {
        string a = Get(c, "a");
        if (a == "mt_start" || a == "parkour" || a == "pk_rebuild" || a == "race_open") LeaveDownhill();
        if (a == "mt_start" || a == "parkour" || a == "pk_rebuild" || a == "race_open") ModeChosen = true; else if (a == "race_stop") ModeChosen = false;
        Ped p = P;
        Vehicle v = p.IsInVehicle() ? p.CurrentVehicle : null;
        if (Caged && (HoldSet.Contains(a) || a.StartsWith("flag_")))
        {
            Held.Add(c); Deferred = true; Sub("~y~Gift queued until jail ends");
            return;
        }
        if (RS != 0 && !a.StartsWith("race_")) RAuto(c);
        switch (a)
        {
            case "ramp":
                {
                    int rn = Math.Min(N(c, 1), 12);
                    for (int ri = 0; ri < rn; ri++) MakeRamp(ri, c);
                    break;
                }
            case "car": { Vehicle n = GiveCar(Cars); Tag(n, c, 2.6f); Extras(Cars, N(c, 1) - 1, false); break; }
            case "modcar": { Vehicle n = GiveCar(ModCars); if (n != null) { Tune(n); Tag(n, c, 2.6f); } Extras(ModCars, N(c, 1) - 1, true); break; }
            case "bike": { Vehicle n = GiveCar(Bikes); Tag(n, c, 2.2f); Extras(Bikes, N(c, 1) - 1, false); break; }
            case "carlock": BuildCage(T(c, 20) * Math.Min(N(c, 1), 100), c); break;
            case "cageoff": ReduceCage(T(c, 20) * Math.Min(N(c, 1), 100)); break;
            case "rotten":
                {
                    Vehicle n = GiveCar(new string[] { "ratloader", "ratloader2", "bfinjection" });
                    if (n != null) { n.DirtLevel = 15f; for (int i = 0; i < 3; i++) Function.Call(Hash.SET_VEHICLE_DAMAGE, n.Handle, Rf(-1, 1), Rf(-2, 2), 0f, 500f, 500f, true); n.EngineHealth = 350f; Tag(n, c, 2.6f); }
                    Extras(new string[] { "ratloader", "ratloader2", "bfinjection" }, N(c, 1) - 1, false);
                    break;
                }
            case "rccar": { Vehicle n = GiveCar(new string[] { "rcbandito", "panto" }); Tag(n, c, 1.2f); Extras(new string[] { "rcbandito", "panto" }, N(c, 1) - 1, false); break; }
            case "truck": Rep(N(c, 1), 3, 2, 600, delegate(int k) { Vehicle n = Chaser("phantom", "s_m_m_trucker_01", null, 35f + Math.Min(k, 10) * 14f, 30f, false); if (k < 4) Tag(n, c, 4f); }); break;
            case "bus": Rep(N(c, 1), 3, 2, 500, delegate(int k) { Drop("bus", "s_m_m_gentransport", k, c, 4f); }); break;
            case "tank": Rep(N(c, 1), 3, 2, 500, delegate(int k) { Drop("rhino", "s_m_y_marine_01", k, c, 3.5f); }); break;
            case "copbike": Rep(N(c, 1), 3, 2, 600, delegate(int k) { Vehicle n = Chaser("policeb", "s_m_y_cop_01", "weapon_pistol", 70f + Math.Min(k, 10) * 14f, 35f, false); if (k < 4) Tag(n, c, 2.2f); }); break;
            case "rpgbike": Rep(N(c, 1), 3, 2, 600, delegate(int k) { Vehicle n = Chaser("bati", "s_m_y_cop_01", "weapon_rpg", 50f + Math.Min(k, 10) * 14f, 5f, true); if (k < 4) Tag(n, c, 2.2f); }); break;
            case "tankdrop":
                {
                    Vehicle pl = Car("titan", p.Position - p.ForwardVector * 60f + new Vector3(0, 0, 45f), p.Heading, false);
                    if (pl != null) { pl.HasGravity = false; pl.ForwardSpeed = 60f; Track(pl, 8, true); }
                    Rep(N(c, 1), 3, 2, 500, delegate(int k) { Drop("rhino", "s_m_y_marine_01", k, c, 3.5f); });
                    break;
                }
            case "smashcar":
                {
                    Vehicle tv = v;
                    if (tv == null) { foreach (Vehicle x in World.GetNearbyVehicles(p.Position, 12f)) { if (x != null && x.Exists()) { tv = x; break; } } }
                    if (tv != null) Dismantle(tv);
                    break;
                }
            case "fixcar": if (v != null) { v.Repair(); v.DirtLevel = 0f; Function.Call(Hash.SET_VEHICLE_UNDRIVEABLE, v.Handle, false); } break;
            case "turbo2": StackBoost("boost2", 3500, 1.5f, N(c, 1)); break;
            case "turbo": StackBoost("boost", 2500, 1f, N(c, 1)); break;
            case "explodecar": if (v != null) Function.Call(Hash.EXPLODE_VEHICLE, v.Handle, true, false); break;
            case "delcar": if (v != null) { Vector3 vel = v.Velocity; v.Delete(); Dazed(vel); } break;
            case "eject": if (v != null) { Vector3 vel = v.Velocity; Function.Call(Hash.TASK_LEAVE_VEHICLE, p.Handle, v.Handle, 16); Dazed(vel); } break;
            case "swapcar":
                {
                    foreach (Vehicle x in World.GetNearbyVehicles(p.Position, 90f))
                    {
                        if (x == v || x.IsDead) continue;
                        if (x.Driver != null && x.Driver.Exists()) Function.Call(Hash.TASK_LEAVE_VEHICLE, x.Driver.Handle, x.Handle, 16);
                        p.SetIntoVehicle(x, VehicleSeat.Driver); break;
                    }
                    break;
                }
            case "weapons": foreach (string w in Guns) Function.Call(Hash.GIVE_WEAPON_TO_PED, p.Handle, Hs(w), 500, false, false); break;
            case "noweapons": Function.Call(Hash.REMOVE_ALL_PED_WEAPONS, p.Handle, true); break;
            case "heal": { int h; if (!int.TryParse(Get(c, "v"), out h) || h <= 0) h = GiftHp; AddHp(h * N(c, 1)); break; }
            case "hp": { int h; if (int.TryParse(Get(c, "v"), out h) && h > 0 && h != LastWebHp) { LastWebHp = h; SetHp(h); } break; }
            case "hpadd": { int h; if (int.TryParse(Get(c, "v"), out h)) SetHp(HpShown() + h); break; }
            case "cp_here": Spawn = p.Position; HasSpawn = true; SaveSpawn(); Sub("~g~Respawn point saved here"); break;
            case "wins_add": Wins++; break;
            case "wins_sub": Wins--; break;
            case "wins_reset": Wins = 0; Losses = 0; break;
            case "armor": p.Armor = 100; p.IsInvincible = true; Ext("shield", Du(c, 15)); Sub("~b~Shield"); break;
            case "kill": p.Kill(); break;
            case "police": Wanted = 3; break;
            case "star_up": Wanted = Math.Min(5, Wanted + N(c, 1)); break;
            case "star_down": Wanted = Math.Max(0, Wanted - N(c, 1)); break;
            case "mt_start": try { MountainLook(); } catch { } RStop(); ExitParkour(); CpArmed = false; CpIn = DateTime.MinValue; MtOn = true; MtBase = T(c, 20) * 60; MtEnd = DateTime.Now.AddSeconds(MtBase); CpArmed = true; Function.Call(Hash.SET_NEW_WAYPOINT, CpPos.X, CpPos.Y); Sub("~y~Route set on the map"); break;
            case "mt_add": MtEnd = MtEnd.AddSeconds(T(c, 60) * N(c, 1)); break;
            case "mt_sub": MtEnd = MtEnd.AddSeconds(-T(c, 60) * N(c, 1)); break;
            case "mt_tp": TP(Top); break;
            case "mt_stop": MtOn = false; try { MountainLook(); } catch { } Sub("~y~Mountain OFF"); break;
            case "mt_tpstart": TP(HasSpawn ? Spawn : Spots[0]); break;
            case "mt_gps": MtGps = !MtGps; if (MtGps) Function.Call(Hash.SET_NEW_WAYPOINT, CpPos.X, CpPos.Y); else Function.Call(Hash.SET_WAYPOINT_OFF); Sub(MtGps ? "~y~GPS ON" : "~y~GPS OFF"); break;
            case "mt_timer": MtOn = !MtOn; if (MtOn) MtEnd = DateTime.Now.AddSeconds(MtBase); Sub(MtOn ? "~y~Mountain timer ON" : "~y~Mountain timer OFF"); break;
            case "laser": Ext("laser", Du(c, 15)); Sub("~r~LASER EYES - hold fire"); break;
            case "superman": Ext("superman", Du(c, 20)); Function.Call(Hash.SET_PED_GRAVITY, p.Handle, false); Function.Call(Hash.SET_PED_CAN_RAGDOLL, p.Handle, false); Sub("~b~SUPERMAN - W fly / Shift boost / Space up / Ctrl down"); break;
            case "gravgun": Ext("gravgun", Du(c, 20)); Sub("~p~GRAVITY GUN - hold aim to grab, fire to throw"); break;
            case "kong": Ext("kong", Du(c, 20)); Sub("~o~KING KONG - fire to smash"); break;
            case "atk_rpg": Atk("weapon_rpg", "g_m_y_lost_01", c, 25f); break;
            case "atk_mg": Atk("weapon_combatmg", "g_m_y_mexgoon_01", c, 20f); break;
            case "atk_pistol": Atk("weapon_pistol", "g_m_y_ballasout_01", c, 16f); break;
            case "atk_melee": Atk("weapon_bat", "g_m_y_famca_01", c, 10f); break;
            case "atk_pigs": AtkClear(true); break;
            case "atk_remove": AtkClear(false); break;
            case "ragdoll": Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, Math.Min(10, T(c, 5)) * 1000, Math.Min(10, T(c, 5)) * 1000, 0, false, false, false); break;
            case "military": TP(new Vector3(-2012f, 3015f, 33f)); break;
            case "funfair": TP(new Vector3(-1640f, -1090f, 14f)); break;
            case "randtp": TP(Spots[R.Next(Spots.Length)]); break;
            case "parachute":
                Function.Call(Hash.GIVE_WEAPON_TO_PED, p.Handle, unchecked((int)0xFBAB5776u), 1, false, true);
                Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, p.Handle, p.Position.X, p.Position.Y, p.Position.Z + 450f, false, false, true);
                break;
            case "day": Ext("wxgift", 40); Function.Call(Hash.SET_CLOCK_TIME, 12, 0, 0); Function.Call(Hash.SET_WEATHER_TYPE_NOW_PERSIST, "EXTRASUNNY"); break;
            case "night": Ext("wxgift", 40); Function.Call(Hash.SET_CLOCK_TIME, 0, 0, 0); Function.Call(Hash.SET_WEATHER_TYPE_NOW_PERSIST, "CLEAR"); break;
            case "storm": Ext("wxgift", 40); Function.Call(Hash.SET_CLOCK_TIME, 23, 0, 0); Function.Call(Hash.SET_WEATHER_TYPE_NOW_PERSIST, "THUNDER"); break;
            case "monkeys": Many(new string[] { "u_m_y_pogo_01" }, "weapon_machete", N(c, 5), 14f, c, true); break;
            case "gang": Many(new string[] { "g_m_y_ballasout_01", "g_m_y_mexgoon_01", "g_m_y_famca_01", "g_m_y_lost_01" }, "weapon_smg", N(c, 6), 20f, c, true); break;
            case "gunman": Many(new string[] { "g_m_y_mexgoon_01" }, "weapon_assaultrifle", N(c, 1), 14f, c, true); break;
            case "rpgguy": Many(new string[] { "g_m_y_lost_01" }, "weapon_rpg", N(c, 1), 25f, c, true); break;
            case "alien": SpawnAliens(c, N(c, 1)); break;
            case "zombie": SpawnZombies(c, N(c, 1)); break;
            case "lowgrav": Ext("lowgrav", Du(c, 15)); Function.Call((Hash)0x740E14FAD5842351UL, 2); Sub("~b~LOW GRAVITY"); break;
            case "bounce": Ext("bounce", Du(c, 12)); Sub("~y~BOUNCY CAR"); break;
            case "icegrip": Ext("icegrip", Du(c, 15)); Sub("~b~ICE ROAD"); break;
            case "clown": Many(new string[] { "s_m_y_clown_01" }, "weapon_machete", N(c, 1), 12f, c, true); break;
            case "fighter": Many(new string[] { "g_m_y_mexgoon_01" }, "weapon_unarmed", N(c, 1), 10f, c, true); break;
            case "enemies": Many(new string[] { "g_m_y_ballasout_01", "g_m_y_mexgoon_01", "s_m_y_cop_01" }, "weapon_pistol", N(c, 6), 18f, c, true); break;
            case "ally": Many(new string[] { "s_m_y_marine_01" }, "weapon_carbinerifle", N(c, 2), 5f, c, false); break;
            case "citywar":
                foreach (Ped x in World.GetNearbyPeds(p.Position, 120f))
                {
                    if (x == p || x.IsDead || x.IsPlayer) continue;
                    Function.Call(Hash.GIVE_WEAPON_TO_PED, x.Handle, Hs(R.Next(2) == 0 ? "weapon_pistol" : "weapon_bat"), 200, false, true);
                    Keep(x);
                    Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, x.Handle, 46, true);
                    Function.Call(Hash.TASK_COMBAT_PED, x.Handle, p.Handle, 0, 16);
                }
                break;
            case "slap": SlapLeft += N(c, 1); SlapC = c; SlapNext = DateTime.Now; break;
            case "quake": SetPw("quake", c); Ext("quake", Du(c, 8)); Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "ROAD_VIBRATION_SHAKE", 4f); break;
            case "blackhole": Bh = p.Position + new Vector3(0, 0, 260f); Ext("blackhole", Du(c, 12)); BhId = Clean(Get(c, "id")); BhName = Get(c, "u"); BhPic = null; Sub("~p~BLACK HOLE!"); break;
            case "ignite": Ext("fire", Du(c, 8)); Function.Call(Hash.START_ENTITY_FIRE, p.Handle); break;
            case "fartfire": StartLaunch(); break;
            case "crazytraffic": Ext("crazy", Du(c, 10)); break;
            case "rainbow": Ext("rainbow", Du(c, 15)); break;
            case "speedup": Ext("speedup", Du(c, 15)); break;
            case "slowdown": Ext("slowdown", Du(c, 15)); break;
            case "jumpup": Ext("jumpup", Du(c, 20)); break;
            case "jumpdown": Ext("jumpdown", Du(c, 20)); break;
            case "gasstuck": Ext("gas", Du(c, 8)); break;
            case "meteors": { int pc = Math.Min(N(c, 1), 4); Rep(pc, 1, 1, 2500, delegate(int k) { SpawnPlanet(); }); break; }
            case "nuke": SetPw("nuke", c); Ext("nuke", Du(c, 6)); Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "LARGE_EXPLOSION_SHAKE", 2f); break;
            case "drunk":
                Function.Call(Hash.REQUEST_ANIM_SET, "MOVE_M@DRUNK@VERYDRUNK");
                for (int i = 0; i < 100 && !Function.Call<bool>(Hash.HAS_ANIM_SET_LOADED, "MOVE_M@DRUNK@VERYDRUNK"); i++) Script.Wait(10);
                Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, p.Handle, "MOVE_M@DRUNK@VERYDRUNK", 1f);
                Function.Call(Hash.SET_PED_IS_DRUNK, p.Handle, true);
                Function.Call(Hash.SET_TIMECYCLE_MODIFIER, "drug_drive_blend01");
                Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "DRUNK_SHAKE", 1.2f);
                Ext("drunk", Du(c, 20));
                break;
            case "cam_first":
            case "cam_far":
                if (!Fx.ContainsKey("cam")) CamOld = Function.Call<int>(Hash.GET_FOLLOW_PED_CAM_VIEW_MODE);
                int mode = a == "cam_first" ? 4 : 2;
                Function.Call(Hash.SET_FOLLOW_PED_CAM_VIEW_MODE, mode);
                Function.Call(Hash.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE, mode);
                Ext("cam", Du(c, 15));
                break;
            case "ball":
                {
                    int bs = T(c, 25);
                    Rep(N(c, 1), 3, 2, 400, delegate(int k) { MakeBall(bs, k == 0); });
                    break;
                }
            case "plane": Plane(new string[] { "luxor", "luxor2", "shamal", "besra", "cuban800", "velum", "velum2", "mammatus", "dodo", "nimbus", "vestra", "stunt", "duster", "miljet", "titan", "cargoplane", "hydra", "lazer", "nokota", "strikeforce", "molotok", "starling", "seabreeze", "tula", "rogue", "pyro", "mogul", "howard", "bombushka", "alphaz1", "maverick", "frogger", "swift", "supervolito", "buzzard", "annihilator", "savage", "valkyrie", "havok", "volatus", "skylift", "cargobob", "akula", "hunter" }); break;
            case "plane_lazer": Plane(new string[] { "lazer" }); break;
            case "angrycop":
                Rep(N(c, 1), 3, 2, 600, delegate(int k)
                {
                    Vehicle n = Chaser("oppressor", "a_m_y_hippy_01", "weapon_rpg", 60f + Math.Min(k, 10) * 14f, 30f, true);
                    if (n == null) return;
                    if (k < 4) Tag(n, c, 2.6f);
                    Ped rd = n.GetPedOnSeat(VehicleSeat.Driver);
                    if (rd != null) { Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, rd.Handle, 3, false); Function.Call(Hash.SET_PED_CAN_BE_KNOCKED_OFF_VEHICLE, rd.Handle, 1); Riders.Add(rd); }
                });
                break;
            case "parkour": RStop(); StartParkour(); break;
            case "pk_rebuild": RStop(); PkClear(); StartParkour(); break;
            case "race_open": REnter(); break;
            case "race_start": RGo(); break;
            case "race_time": if (RS == 1) RLobbyEnd = RLobbyEnd.AddSeconds(60); break;
            case "race_stop": RStop(); Sub("~y~Race stopped"); break;
            case "race_join": case "race_boost": case "race_turbo": case "race_rocket": case "race_helper": case "race_jump": RAct(a, c); break;
            case "race_test": RTest(N(c, 5)); break;
            case "race_cam": RAutoCam = !RAutoCam; RNextCut = 0; Sub(RAutoCam ? "~g~Auto camera ON" : "~y~Auto camera OFF"); break;
            case "race_view": RView = RView % 6 + 1; RAutoCam = false; RTsSet = false; RCamInit = false; break;
            case "pk_clear": ExitParkour(); break;
            case "carjump": { Entity je = v != null ? (Entity)v : (Entity)p; je.Velocity = new Vector3(je.Velocity.X, je.Velocity.Y, 5.5f); break; }
            case "key_w": Ext("key_w", Du(c, 1)); break;
            case "key_s": Ext("key_s", Du(c, 1)); break;
            case "key_a": Ext("key_a", Du(c, 1)); break;
            case "key_d": Ext("key_d", Du(c, 1)); break;
            default: if (a.StartsWith("flag_")) DoFlag(a.Substring(5), c); else if (!NewFx(a, c)) Sub("?? " + a); break;
        }
    }

    void MakeBall(int bs, bool label)
    {
        Prop b = null;
        foreach (string bm in new string[] { "stt_prop_stunt_soccer_ball", "prop_beach_volball01" })
        {
            Model md = new Model(bm); if (!md.IsValid) continue; md.Request(3000);
            b = World.CreateProp(md, P.Position + new Vector3(Rf(-1.2f, 1.2f), Rf(-1.2f, 1.2f), 2.5f), true, false); md.MarkAsNoLongerNeeded();
            if (b != null) break;
        }
        if (b == null) return;
        b.IsPositionFrozen = false; b.HasGravity = true; Function.Call(Hash.ACTIVATE_PHYSICS, b.Handle); b.Velocity = new Vector3(0, 0, -4f);
        Track(b, bs, true);
        Spawned(b, 2.6f);
        if (label) { Lbl l = new Lbl(); l.E = b; l.Name = "OVERLYASMARO"; l.Id = ""; l.H = 1.6f; l.Until = DateTime.Now.AddSeconds(bs); Lbls.Add(l); Sub("~r~OVERLYASMARO BALL!"); }
    }

    void End(string n)
    {
        Ped p = P;
        Pw.Remove(n);
        switch (n)
        {
            case "boost":
            case "boost2": BoostLvl.Remove(n); break;
            case "quake": Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true); break;
            case "blackhole": BhRelease(); break;
            case "lowgrav": Function.Call((Hash)0x740E14FAD5842351UL, 0); break;
            case "icegrip": if (p.IsInVehicle()) Function.Call((Hash)0x222FF6A823D122E2UL, p.CurrentVehicle.Handle, false); break;
            case "fire": Function.Call(Hash.STOP_ENTITY_FIRE, p.Handle); break;
            case "superman": Function.Call(Hash.SET_PED_GRAVITY, p.Handle, true); Function.Call(Hash.SET_PED_CAN_RAGDOLL, p.Handle, true); break;
            case "gravgun": GravE = null; break;
            case "fart": if (PtfxH != 0) Function.Call(Hash.REMOVE_PARTICLE_FX, PtfxH, false); PtfxH = 0; break;
            case "freeze": if (Ok(FrzE)) FrzE.IsPositionFrozen = false; break;
            case "cage": EndCage(); break;
            case "wreck": if (Ok(WreckV)) Function.Call(Hash.SET_ENTITY_PROOFS, WreckV.Handle, false, false, false, false, false, false, false, false); break;
            case "shield": p.IsInvincible = false; break;
            case "lock": if (Ok(LockV)) Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED, LockV.Handle, 1); break;
            case "speedup":
            case "slowdown": Function.Call(Hash.SET_PED_MOVE_RATE_OVERRIDE, p.Handle, 1f); break;
            case "cam":
                Function.Call(Hash.SET_FOLLOW_PED_CAM_VIEW_MODE, CamOld);
                Function.Call(Hash.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE, CamOld);
                break;
            case "drunk":
                Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, p.Handle, 1f);
                Function.Call(Hash.SET_PED_IS_DRUNK, p.Handle, false);
                Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
                Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true);
                break;
        }
    }

    Color Hsv(float h)
    {
        float x = 1f - Math.Abs((h / 60f) % 2f - 1f);
        float r = 0, g = 0, b = 0;
        if (h < 60) { r = 1; g = x; } else if (h < 120) { r = x; g = 1; } else if (h < 180) { g = 1; b = x; }
        else if (h < 240) { g = x; b = 1; } else if (h < 300) { r = x; b = 1; } else { r = 1; b = x; }
        return Color.FromArgb((int)(r * 255), (int)(g * 255), (int)(b * 255));
    }

    void TurboKick(float m)
    {
        Function.Call((Hash)0x2206BF9A37B7F724UL, "RaceTurbo", 0, false);
        Ped q = P;
        if (!q.IsInVehicle()) q.Velocity = new Vector3(q.Velocity.X, q.Velocity.Y, 11f * m);
        CamKick(m); Sub("~y~TURBO!");
    }
    Vector3 CpPos = new Vector3(501.6f, 5603.9f, 796.9f);
    readonly List<Ped> Riders = new List<Ped>();

    // =====================================================================
    //  تعديلات: ريسبن محفوظ (F10 / زر الصفحة) + اختيار F6 (1 جبل / 2 باركور) + باركور الطيحة + أعلام الدول
    // =====================================================================
    void LoadSpawn() { try { string f = Path.Combine(Dir, "spawn.txt"); if (File.Exists(f)) { string[] s = File.ReadAllText(f).Split(','); Spawn = new Vector3(float.Parse(s[0], CultureInfo.InvariantCulture), float.Parse(s[1], CultureInfo.InvariantCulture), float.Parse(s[2], CultureInfo.InvariantCulture)); HasSpawn = true; } } catch { } }
    void SaveSpawn() { try { File.WriteAllText(Path.Combine(Dir, "spawn.txt"), Spawn.X.ToString(CultureInfo.InvariantCulture) + "," + Spawn.Y.ToString(CultureInfo.InvariantCulture) + "," + Spawn.Z.ToString(CultureInfo.InvariantCulture)); } catch { } }

    bool ModeChosen; readonly DateTime HintT0 = DateTime.Now;
    void PickTick()
    {
        DownhillSync();
        if (Shared("asmaro.dh.menu")) return;
        if (MenuOn) { try { MenuDraw(); } catch (Exception ex) { PolErr("MENU", ex); } return; }
        if (!ModeChosen && RS == 0 && !PolOn)
        {
            double ph = (DateTime.Now - HintT0).TotalSeconds % 9.5;
            if (ph < 4.5)
            {
                Rect(0.5f, 0.47f, 0.54f, 0.19f, 0, 0, 0, 185);
                Rect(0.5f, 0.375f, 0.54f, 0.004f, 255, 205, 40, 255);
                Rect(0.5f, 0.565f, 0.54f, 0.004f, 255, 205, 40, 255);
                Txt("PRESS  F6", 0.5f, 0.395f, 2.3f, 255, 225, 40);
                Txt("MENU:   MOUNTAIN  /  DOWNHILL  /  PARKOUR  /  RACE", 0.5f, 0.505f, 0.55f, 255, 255, 255);
            }
        }
    }
    static int KeyDigit(Keys k)
    {
        if (k >= Keys.D0 && k <= Keys.D9) return (int)k - (int)Keys.D0;
        if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return (int)k - (int)Keys.NumPad0;
        return -1;
    }
    void OnKey(object sender, KeyEventArgs e)
    {
        if (Shared("asmaro.dh.menu")) return; // قائمة داون هيل مفتوحة
        if (e.KeyCode == Keys.NumPad0) return; // تيربو طول ما هو مكبوس (SoftTurbo / TurboTick)
        if (e.KeyCode == Keys.Decimal) { if (!MenuOn && PkOn) PkRespawn(); return; }
        RKeys(e);
        if (MenuOn) { try { MenuKey(e); } catch (Exception ex) { PolErr("MENU", ex); } return; }
        if (e.KeyCode == Keys.F6) { MenuOn = true; return; }
        if (PolOn && RS == 0) { try { PolKey(e); } catch (Exception ex) { PolErr("POLICE", ex); } }
        if (e.KeyCode == Keys.F7 && RS == 0) { RA = P.Position; RH = P.Heading; RSave(); Sub("~g~Race start line saved here (face the direction of the race)"); }
        else if (e.KeyCode == Keys.F11 && !(AsmaroDownhill.Inst != null && AsmaroDownhill.Inst.Active)) { Dictionary<string, string> c = new Dictionary<string, string>(); c["a"] = "mt_start"; c["t"] = "20"; Run(c); }
        else if (e.KeyCode == Keys.F9) Sub("~y~F9 disabled: the summit circle is fixed. Use F10 to save your respawn point");
        else if (e.KeyCode == Keys.F10) { Spawn = P.Position; HasSpawn = true; SaveSpawn(); Sub("~g~Respawn point saved here"); }
    }

    // ---------------- أزرار W/A/S/D من التيك توك ----------------
    // تيربو الجبل: طول ما صفر النومباد مكبوس، مع نار وشرار متل النزول
    bool MtHeld;
    void SoftTurbo(Vehicle v)
    {
        if (AsmaroDownhill.Inst == null || AsmaroDownhill.Inst.Active) return; // داون هيل إلو تيربوه
        bool held = Game.IsKeyPressed(Keys.NumPad0) && v != null && !MenuOn && !Shared("asmaro.dh.menu");
        if (held)
        {
            if (!MtHeld) Function.Call((Hash)0x2206BF9A37B7F724UL, "RaceTurbo", 0, false);
            bool air = v.IsInAir;
            if (!air)
            {
                Vector3 f = v.ForwardVector;
                float cur = Vector3.Dot(v.Velocity, f);
                if (cur > -2f && cur < 69f) v.Velocity = v.Velocity + f * Math.Min(69f - cur, 0.75f);
            }
            AsmaroDownhill.Inst.Flames(v, air);
            Txt("TURBO", 0.5f, 0.86f, 0.6f, 255, 170, 0);
        }
        MtHeld = held;
    }
    void KeysFx(Vehicle v)
    {
        if (Fx.ContainsKey("key_w")) { if (v != null) Function.Call((Hash)0xE8A25867FBA3B05EUL, 0, 71, 1f); else Function.Call((Hash)0xE8A25867FBA3B05EUL, 0, 31, -1f); }
        if (Fx.ContainsKey("key_s")) { if (v != null) Function.Call((Hash)0xE8A25867FBA3B05EUL, 0, 72, 1f); else Function.Call((Hash)0xE8A25867FBA3B05EUL, 0, 31, 1f); }
        if (Fx.ContainsKey("key_a")) { if (v != null) Function.Call((Hash)0xE8A25867FBA3B05EUL, 0, 59, -1f); else Function.Call((Hash)0xE8A25867FBA3B05EUL, 0, 30, -1f); }
        if (Fx.ContainsKey("key_d")) { if (v != null) Function.Call((Hash)0xE8A25867FBA3B05EUL, 0, 59, 1f); else Function.Call((Hash)0xE8A25867FBA3B05EUL, 0, 30, 1f); }
    }

    // ---------------- باركور الطيحة ----------------
    class Pm { public Model M; public Vector3 C; public float Len, Wid, H; public bool AlongX; }
    class PkItem { public Pm M; public Vector3 C; public float Pitch; public int Tint; }
    readonly List<Prop> PkProps = new List<Prop>();
    readonly List<PkItem> PkItems = new List<PkItem>();
    Pm PkTr, PkWl; Vector3 PkCur, PkStart, PkFin; float PkLow; int PkWalls;
    bool PkOn, PkBuilding; DateTime PkIn = DateTime.MinValue;
    const float PkR = 4.2f; const int PkSecs = 10;
    static readonly Vector3 PkOrigin = new Vector3(-3000f, -2800f, 540f);

    Pm LoadPm(string[] names)
    {
        foreach (string n in names)
        {
            try
            {
                Model md = new Model(n);
                if (!md.IsValid) continue;
                md.Request(3000);
                if (!md.IsLoaded) continue;
                OutputArgument a = new OutputArgument(), b = new OutputArgument();
                Function.Call((Hash)0x03E8D3D5F549087AUL, md.Hash, a, b);
                Vector3 mn = a.GetResult<Vector3>(), mx = b.GetResult<Vector3>();
                Pm p = new Pm(); p.M = md;
                p.C = (mn + mx) * 0.5f;
                float dx = mx.X - mn.X, dy = mx.Y - mn.Y; p.H = mx.Z - mn.Z;
                p.AlongX = dx > dy * 1.05f;
                p.Len = p.AlongX ? dx : dy; p.Wid = p.AlongX ? dy : dx;
                if (p.Len < 1f || p.Wid < 1f || p.H < 0.05f) continue;
                return p;
            }
            catch { }
        }
        return null;
    }

    // تدوير: رول حول Y، بعدين بيتش حول X، بعدين يو حول Z (نفس ترتيب اللعبة)
    Vector3 Rot3(Vector3 v, float pitch, float roll, float yaw)
    {
        double p = pitch * Math.PI / 180.0, r = roll * Math.PI / 180.0, y = yaw * Math.PI / 180.0;
        double x1 = v.X * Math.Cos(r) + v.Z * Math.Sin(r), z1 = -v.X * Math.Sin(r) + v.Z * Math.Cos(r), y1 = v.Y;
        double y2 = y1 * Math.Cos(p) - z1 * Math.Sin(p), z2 = y1 * Math.Sin(p) + z1 * Math.Cos(p), x2 = x1;
        double x3 = x2 * Math.Cos(y) - y2 * Math.Sin(y), y3 = x2 * Math.Sin(y) + y2 * Math.Cos(y);
        return new Vector3((float)x3, (float)y3, (float)z2);
    }

    void PkAdd(Pm m, Vector3 c, float pitch, int tint)
    {
        PkItem it = new PkItem(); it.M = m; it.C = c; it.Pitch = pitch; it.Tint = tint; PkItems.Add(it);
    }

    // قطعة طريق: len طول، deg ميلان (موجب = نزول، سالب = طلوع)، cols عدد القطع بالعرض
    void PkSec(float len, float deg, int cols, bool walls, int tint)
    {
        int rows = Math.Max(1, (int)Math.Round(len / PkTr.Len));
        float pitch = -deg;
        double pr = pitch * Math.PI / 180.0;
        Vector3 fwd = new Vector3(0f, (float)Math.Cos(pr), (float)Math.Sin(pr));
        Vector3 nrm = new Vector3(0f, (float)(-Math.Sin(pr)), (float)Math.Cos(pr));
        Vector3 right = new Vector3(1f, 0f, 0f);
        float wd = cols * PkTr.Wid;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                Vector3 cw = PkCur + fwd * (PkTr.Len * (r + 0.5f)) + right * ((c - (cols - 1) / 2f) * PkTr.Wid) - nrm * (PkTr.H / 2f);
                PkAdd(PkTr, cw, pitch, tint);
            }
        if (walls && PkWl != null)
        {
            int wn = (int)Math.Ceiling(rows * PkTr.Len / PkWl.Len);
            if (PkWalls + wn * 2 <= 240)
            {
                PkWalls += wn * 2;
                for (int k = 0; k < wn; k++)
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Vector3 cw = PkCur + fwd * (PkWl.Len * (k + 0.5f)) + right * (sd * (wd / 2f - PkWl.Wid / 2f)) + nrm * (PkWl.H / 2f);
                        PkAdd(PkWl, cw, pitch, tint);
                    }
            }
        }
        PkCur = PkCur + fwd * (rows * PkTr.Len);
        PkLow = Math.Min(PkLow, PkCur.Z);
    }
    void PkGap(float len, float drop) { PkCur = PkCur + new Vector3(0f, len, -drop); PkLow = Math.Min(PkLow, PkCur.Z); }

    readonly List<Vector3> PkChk = new List<Vector3>(); int PkChkI;
    void PkSide(float dx) { PkCur = new Vector3(PkCur.X + dx, PkCur.Y, PkCur.Z); }
    void PkLayout()
    {
        PkItems.Clear(); PkChk.Clear(); PkChkI = 0; PkWalls = 0; PkCur = PkOrigin; PkLow = PkOrigin.Z;
        int big = Math.Max(3, (int)Math.Round(70f / PkTr.Wid));
        int wide = Math.Max(2, (int)Math.Round(22f / PkTr.Wid));
        int mid = Math.Max(1, (int)Math.Round(14f / PkTr.Wid));
        int t = R.Next(8);
        PkSec(100f, 0f, big, false, t);                    // أرضية كبيرة بالبداية
        PkStart = PkOrigin + new Vector3(0f, 22f, 2.2f);
        PkChk.Add(PkStart);
        float[] gaps = { 14f, 16f, 13f, 18f, 15f, 20f, 17f };
        float[] sides = { 0f, 9f, -10f, 11f, -12f, 10f, -9f };
        int[] lanes = { wide, wide, mid, mid, mid, mid, mid };
        for (int i = 0; i < 7; i++)
        {
            t = (t + 1 + R.Next(3)) % 8;
            PkChk.Add(new Vector3(PkCur.X, PkCur.Y + 3f, PkCur.Z + 1.5f));
            PkSec(70f, 17f + i * 1.2f, lanes[i], i < 3, t);   // طيحة (بتصير أحد)
            PkSec(i < 4 ? 30f : 24f, 0f, lanes[i], i < 3, t); // تقطيع قصير
            if (i == 4) PkSec(80f, 0f, 1, false, t);          // جسر رفيع
            PkGap(gaps[i], 4f + 0.5f * i);                    // فتحة
            PkSide(sides[i]);                                 // الطيحة الجاية مزاحة يمين/شمال: لازم تقود صح
            if (i == 2 || i == 5) { PkSec(16f, 0f, mid, false, t); PkGap(14f, 3.5f); }  // جزيرة وفتحة ثانية
        }
        t = (t + 2) % 8;
        PkChk.Add(new Vector3(PkCur.X, PkCur.Y + 3f, PkCur.Z + 1.5f));
        PkSec(110f, 0f, mid, false, t);                    // مدرج تسارع
        PkSec(30f, -20f, mid, false, t);                   // قفزة الشيك بوينت
        PkGap(36f, 14f);
        Vector3 fs = PkCur;
        PkSec(120f, 0f, big, false, t);                    // منصة الشيك بوينت الكبيرة
        PkFin = fs + new Vector3(0f, 50f, 0.15f);
    }

    Prop PkPlace(PkItem it)
    {
        Pm m = it.M;
        float rp = it.Pitch, rr = 0f, ry = 0f;
        if (m.AlongX) { rp = 0f; rr = -it.Pitch; ry = 90f; }
        Vector3 pos = it.C - Rot3(m.C, rp, rr, ry);
        Prop pr = World.CreateProp(m.M, pos, false, false);
        if (pr == null) return null;
        pr.Rotation = new Vector3(rp, rr, ry);
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, pr.Handle, pos.X, pos.Y, pos.Z, false, false, false);
        pr.IsPositionFrozen = true;
        try { Function.Call((Hash)0x5927F96A78577363UL, pr.Handle, 2000); } catch { }
        try { Function.Call((Hash)0x971DA0055324D033UL, pr.Handle, it.Tint); } catch { }
        return pr;
    }
    void PkMake(int from, int to)
    {
        if (!PkBuilding) return;
        for (int i = from; i < to && i < PkItems.Count; i++)
        {
            try { Prop pr = PkPlace(PkItems[i]); if (pr != null) PkProps.Add(pr); } catch { }
        }
    }
    void PkDone()
    {
        if (!PkBuilding) return;
        PkBuilding = false;
        try { PkTr.M.MarkAsNoLongerNeeded(); if (PkWl != null) PkWl.M.MarkAsNoLongerNeeded(); } catch { }
        Fx.Remove("freeze"); if (Ok(FrzE)) FrzE.IsPositionFrozen = false;
        PkOn = true; MtOn = false; PkIn = DateTime.MinValue; PkChkI = 0;
        if (!P.IsInVehicle()) GiveCar(ModCars);
        Sub("~g~PARKOUR ready - GO!");
    }
    void PkClear()
    {
        foreach (Prop q in PkProps) { try { if (Ok(q)) q.Delete(); } catch { } }
        PkProps.Clear(); PkOn = false; PkBuilding = false;
    }
    Vector3 PkHome; bool PkHomeSet, PkMtWas;
    bool InPk() { return PkOn || PkBuilding || (PkHomeSet && P.Position.DistanceTo(PkStart) < 900f); }
    void ExitParkour()
    {
        bool was = InPk() || PkHomeSet;
        PkClear();
        if (!was || !PkHomeSet) return;
        PkHomeSet = false; MtOn = PkMtWas; ModeChosen = false;
        if (MtOn) MtEnd = DateTime.Now.AddSeconds(MtBase);
        Function.Call(Hash.REQUEST_COLLISION_AT_COORD, PkHome.X, PkHome.Y, PkHome.Z);
        TP(PkHome);
        Sub("~g~Back to the city");
    }
    void StartParkour()
    {
        if (PkBuilding) return;
        if (!PkHomeSet) { PkHome = P.Position; PkHomeSet = true; PkMtWas = MtOn; }
        if (PkProps.Count > 20 && Ok(PkProps[0])) { PkOn = true; MtOn = false; PkChkI = 0; PkRespawn(); Sub("~y~PARKOUR!"); return; }
        PkClear();
        PkTr = LoadPm(new string[] { "stt_prop_stunt_track_straight", "stt_prop_stunt_track_straightice", "stt_prop_stunt_track_start", "stt_prop_stunt_track_start_02" });
        if (PkTr == null) { Sub("~r~Parkour: track model not found"); return; }
        PkWl = LoadPm(new string[] { "prop_mp_barrier_02b", "prop_barrier_work06a", "prop_barrier_work05", "prop_barrier_work06b" });
        if (PkWl != null && (PkWl.H < 0.5f || PkWl.H > 4f || PkWl.Len < 1.5f)) PkWl = null;
        PkLayout();
        if (PkItems.Count > 520 || PkItems.Count < 10) { Sub("~r~Parkour: bad piece size (" + PkItems.Count + ")"); PkItems.Clear(); return; }
        PkBuilding = true;
        Entity e = P.IsInVehicle() ? (Entity)P.CurrentVehicle : (Entity)P;
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, e.Handle, PkStart.X, PkStart.Y, PkStart.Z + 1f, false, false, true);
        e.Heading = 0f; e.IsPositionFrozen = true; FrzE = e; Start("freeze", 40);
        Sub("~y~Building parkour...");
        int per = 14;
        for (int b = 0; b * per < PkItems.Count; b++)
        {
            int from = b * per, to = Math.Min(PkItems.Count, from + per);
            After(100 + b * 90, delegate { PkMake(from, to); });
        }
        After(400 + (PkItems.Count / per + 1) * 90, PkDone);
    }
    void PkRespawn()
    {
        Ped p = P;
        if (p.IsInVehicle())
        {
            Vehicle v = p.CurrentVehicle;
            v.Repair();
            Vector3 rs = PkChk.Count > 0 ? PkChk[Math.Min(PkChkI, PkChk.Count - 1)] : PkStart;
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, v.Handle, rs.X, rs.Y, rs.Z + 1f, false, false, true);
            v.Heading = 0f; v.Velocity = Vector3.Zero;
        }
        else
        {
            Vector3 rs2 = PkChk.Count > 0 ? PkChk[Math.Min(PkChkI, PkChk.Count - 1)] : PkStart;
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, p.Handle, rs2.X, rs2.Y, rs2.Z + 1f, false, false, true);
            p.Heading = 0f; GiveCar(ModCars);
        }
        PkIn = DateTime.MinValue;
    }
    void PkTick()
    {
        if (!PkOn || PkBuilding) return;
        Function.Call(Hash.DRAW_MARKER, 25, PkFin.X, PkFin.Y, PkFin.Z + 0.08f, 0f, 0f, 0f, 0f, 0f, 0f, PkR * 2f, PkR * 2f, 1f, 255, 20, 20, 210, false, false, 2, false, 0, 0, false);
        Function.Call(Hash.DRAW_MARKER, 1, PkFin.X, PkFin.Y, PkFin.Z - 1f, 0f, 0f, 0f, 0f, 0f, 0f, 0.5f, 0.5f, 40f, 255, 40, 40, 90, false, false, 2, false, 0, 0, false);
        Txt("PARKOUR", 0.5f, 0.02f, 1.1f, 255, 210, 60);
        for (int ci = PkChkI + 1; ci < PkChk.Count; ci++)
        {
            float cdx = P.Position.X - PkChk[ci].X, cdy = P.Position.Y - PkChk[ci].Y;
            if (cdx * cdx + cdy * cdy < 400f && Math.Abs(P.Position.Z - PkChk[ci].Z) < 12f) { PkChkI = ci; Sub("~g~Checkpoint " + ci); break; }
        }
        if (P.Position.Z < PkLow - 45f) { Sub("~r~Fell! Back to the last checkpoint"); PkRespawn(); return; }
        float dx = P.Position.X - PkFin.X, dy = P.Position.Y - PkFin.Y; double d = Math.Sqrt(dx * dx + dy * dy);
        bool inside = d < PkR && Math.Abs(P.Position.Z - PkFin.Z) < 5f;
        if (!inside) { PkIn = DateTime.MinValue; return; }
        if (PkIn == DateTime.MinValue) PkIn = DateTime.Now;
        int rest = PkSecs - (int)(DateTime.Now - PkIn).TotalSeconds;
        if (rest <= 0)
        {
            Wins++; PkIn = DateTime.MinValue; PkOn = false; Sub("~g~PARKOUR WIN!");
            if (HasSpawn) TP(Spawn); else PkRespawn();
        }
        else Txt("HOLD THE CIRCLE " + rest + "s", 0.5f, 0.22f, 0.9f, 255, 60, 60);
    }

    // ---------------- أعلام الدول (سيارة عشوائية + علم عالي الدقة يرفرف من الشباك) ----------------
    class FlagCar { public Vehicle V; public string Cc; public DateTime Until, Born = DateTime.Now; public bool Painted; }
    readonly List<FlagCar> FlagCars = new List<FlagCar>();
    readonly Dictionary<string, string[]> FlagFr = new Dictionary<string, string[]>();
    readonly HashSet<string> FlagBusy = new HashSet<string>();
    readonly object FGL = new object();
    const int FFR = 12;
    static readonly DateTime T0 = DateTime.Now;

    // بيعمل 12 فريم للعلم وهو يرفرف (صور شفافة بدقة عالية) من صورة العلم الأصلية
    static void MakeFrames(Bitmap src, string cc, string dir, string[] outp)
    {
        int fw = 640, fh = Math.Max(160, (int)(640f * src.Height / src.Width));
        int cw = fw, ch = (int)(fh * 1.3f);
        int strips = 160; float sw = (float)src.Width / strips, dw = (float)fw / strips;
        using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
        {
            ia.SetWrapMode(WrapMode.TileFlipXY);
            for (int k = 0; k < FFR * 2; k++)
            {
                bool mir = k >= FFR; // للعلم الشمال: السارية عاليمين
                string fn = Path.Combine(dir, "f2_" + cc + "_" + k + ".png");
                using (Bitmap bm = new Bitmap(cw, ch, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(bm))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    float ph = (k % FFR) * (float)(2.0 * Math.PI / FFR);
                    for (int s = 0; s < strips; s++)
                    {
                        float u = (float)s / strips;
                        if (mir) u = 1f - u;
                        double w1 = ph - u * 7.0;
                        float amp = fh * (0.015f + 0.075f * u);
                        float dy = (float)(Math.Sin(w1) * amp);
                        float sl = (float)Math.Cos(w1);
                        float hh = fh * (1f - 0.05f * u * Math.Abs(sl));
                        int x0 = (int)(s * dw), x1 = (int)((s + 1) * dw);
                        int y0 = (int)((ch - hh) / 2f + dy), hi = (int)hh;
                        g.DrawImage(src, new Rectangle(x0, y0, x1 - x0 + 1, hi), s * sw, 0f, sw, (float)src.Height, GraphicsUnit.Pixel, ia);
                        using (SolidBrush edge = new SolidBrush(Color.FromArgb(230, 222, 178, 60))) { g.FillRectangle(edge, x0, y0 - 3, x1 - x0 + 1, 4); g.FillRectangle(edge, x0, y0 + hi - 1, x1 - x0 + 1, 4); }
                        float sh = sl * u;
                        int al = sh > 0 ? (int)(sh * 55) : (int)(-sh * 85);
                        if (al > 0) using (SolidBrush br = new SolidBrush(sh > 0 ? Color.FromArgb(al, 255, 255, 255) : Color.FromArgb(al, 0, 0, 0))) g.FillRectangle(br, x0, y0, x1 - x0 + 1, hi);
                    }
                    bm.Save(fn, ImageFormat.Png);
                }
                outp[k] = fn;
            }
        }
    }
    void RequestFlag(string cc)
    {
        lock (FGL) { if (FlagFr.ContainsKey(cc) || FlagBusy.Contains(cc)) return; FlagBusy.Add(cc); }
        ThreadPool.QueueUserWorkItem(delegate
        {
            string fn = Path.Combine(Dir, "flag640_" + cc + ".png");
            try
            {
                byte[] b = null;
                if (File.Exists(fn)) { try { b = File.ReadAllBytes(fn); } catch { } }
                if (b == null)
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | (SecurityProtocolType)192;
                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers[HttpRequestHeader.UserAgent] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36";
                        b = wc.DownloadData("https://flagcdn.com/w640/" + cc + ".png");
                    }
                    try { File.WriteAllBytes(fn, b); } catch { }
                }
                string[] fr = new string[FFR * 2];
                using (MemoryStream ms = new MemoryStream(b))
                using (System.Drawing.Image im = System.Drawing.Image.FromStream(ms))
                using (Bitmap bm = new Bitmap(im))
                {
                    try { Color[] pl = FlagPalette(bm); lock (FGL) FlagPal[cc] = pl; } catch { }
                    MakeFrames(bm, cc, Dir, fr);
                }
                lock (FGL) FlagFr[cc] = fr;
            }
            catch { try { if (File.Exists(fn)) File.Delete(fn); } catch { } }
            lock (FGL) FlagBusy.Remove(cc);
        });
    }
    void DoFlag(string cc, Dictionary<string, string> c)
    {
        if (Array.IndexOf("ps eg iq sy lb jo sa ae kw qa bh om ye ly tn dz ma sd mr so dj km".Split(' '), cc) < 0) return;
        cc = Clean(cc).ToLower();
        RequestFlag(cc);
        string[] pool = R.Next(3) == 0 ? Cars : ModCars;
        Vehicle n = GiveCar(pool);
        if (n == null) return;
        Tag(n, c, 2.6f);
        if (AsmaroDownhill.Inst != null) AsmaroDownhill.Inst.SetFlag(Clean(Get(c, "id")), cc);
        FlagCar f = new FlagCar(); f.V = n; f.Cc = cc; f.Until = DateTime.Now.AddSeconds(Du(c, 90));
        FlagCars.Add(f);
        if (FlagCars.Count > 4) FlagCars.RemoveAt(0);
    }
    void Sph(Vector3 w, float rad, int r, int g, int b)
    {
        Function.Call(Hash.DRAW_MARKER, 28, w.X, w.Y, w.Z, 0f, 0f, 0f, 0f, 0f, 0f, rad * 2f, rad * 2f, rad * 2f, r, g, b, 255, false, false, 2, false, 0, 0, false);
    }
    void Tri2(Vector3 a, Vector3 b, Vector3 c, int r, int g, int bl) { Tri(a, b, c, r, g, bl); Tri(c, b, a, r, g, bl); }
    Vector3 Wl(Vector3 ex, Vector3 ey, Vector3 ez, Vector3 l) { return ex * l.X + ey * l.Y + ez * l.Z; }

    // رسم صورة PNG بحجم/موضع حر (الزاوية العليا اليسرى، hN = الارتفاع نسبة لارتفاع الشاشة)
    bool DrawSpr(string file, float nxl, float nyt, float hN, float asp, bool rightEdge)
    {
        if (!SprInit) InitSpr();
        if (!SprOk || file == null) return false;
        try
        {
            object s;
            if (!SprCache.TryGetValue(file, out s))
            {
                if (!File.Exists(file)) return false;
                s = SprCtor.Invoke(new object[] { file, new SizeF(10f, 10f), new PointF(0f, 0f) });
                SprCache[file] = s;
            }
            float w0, h0;
            if (SprScaled) { w0 = 720f * Function.Call<float>(Hash.GET_ASPECT_RATIO, false); h0 = 720f; }
            else
            {
                OutputArgument rx = new OutputArgument(), ry = new OutputArgument();
                Function.Call(Hash.GET_ACTUAL_SCREEN_RESOLUTION, rx, ry);
                w0 = rx.GetResult<int>(); h0 = ry.GetResult<int>();
            }
            float hh = h0 * hN, ww = hh * asp;
            float x = nxl * w0; if (rightEdge) x -= ww;
            SprPos.SetValue(s, new PointF(x, nyt * h0), null);
            SprSize.SetValue(s, new SizeF(ww, hh), null);
            SprDraw.Invoke(s, null);
            return true;
        }
        catch { SprBad++; if (SprBad > 6) SprOk = false; return false; }
    }

    bool Proj(Vector3 w, out float sx, out float sy)
    {
        OutputArgument ox = new OutputArgument(), oy = new OutputArgument();
        sx = 0f; sy = 0f;
        if (!Function.Call<bool>((Hash)0x34E82F05DF2974F5UL, w.X, w.Y, w.Z, ox, oy)) return false;
        sx = ox.GetResult<float>(); sy = oy.GetResult<float>();
        return true;
    }

    void DrawFlags()
    {
        if (FlagCars.Count == 0) return;
        DateTime now = DateTime.Now; double t = (now - T0).TotalSeconds;
        for (int i = FlagCars.Count - 1; i >= 0; i--)
        {
            FlagCar f = FlagCars[i];
            if (!Ok(f.V) || now > f.Until) { FlagCars.RemoveAt(i); continue; }
            if (!f.Painted) { try { PaintFlagCar(f); } catch { f.Painted = true; } }
            if (f.V.Position.DistanceTo(P.Position) > 150f) continue;
            string[] fr = null;
            lock (FGL) { if (!FlagFr.TryGetValue(f.Cc, out fr)) fr = null; }
            DrawFlag(f, fr, t);
        }
    }
    void DrawFlag(FlagCar f, string[] fr, double t)
    {
        Vehicle v = f.V;
        Vector3 o = v.GetOffsetPosition(new Vector3(0f, 0f, 0f));
        Vector3 ex = v.GetOffsetPosition(new Vector3(1f, 0f, 0f)) - o;
        Vector3 ey = v.GetOffsetPosition(new Vector3(0f, 1f, 0f)) - o;
        Vector3 ez = v.GetOffsetPosition(new Vector3(0f, 0f, 1f)) - o;
        // مين من الساريتين ظاهرة عالشمال عالشاشة (ليرفرف كل علم لبرّا)
        float ax, ay, bx, by;
        bool okA = Proj(o + Wl(ex, ey, ez, new Vector3(1.05f, -1.35f, 2.2f)), out ax, out ay);
        bool okB = Proj(o + Wl(ex, ey, ez, new Vector3(-1.05f, -1.35f, 2.2f)), out bx, out by);
        bool rightIsLeft = okA && okB && ax < bx;
        DrawPole(o, ex, ey, ez, 1f, rightIsLeft, fr, t);
        DrawPole(o, ex, ey, ez, -1f, !rightIsLeft, fr, t);
    }
    void DrawPole(Vector3 o, Vector3 ex, Vector3 ey, Vector3 ez, float sd, bool toLeft, string[] fr, double t)
    {
        Vector3 bp = new Vector3(0.85f * sd, -1.20f, 0.55f), tp = new Vector3(1.15f * sd, -1.40f, 2.90f);
        Vector3 dv = tp - bp; float pl = dv.Length(); Vector3 d = dv * (1f / pl);
        // الخشبة: شريطين متقاطعين ناعمين + حلقات دهبية
        Vector3 u1 = new Vector3(0f, 0.04f, 0f), u2 = new Vector3(-d.Z * 0.04f, 0f, d.X * 0.04f);
        Quad(o + Wl(ex, ey, ez, bp - u1), o + Wl(ex, ey, ez, bp + u1), o + Wl(ex, ey, ez, tp + u1), o + Wl(ex, ey, ez, tp - u1), 150, 98, 50);
        Quad(o + Wl(ex, ey, ez, bp - u2), o + Wl(ex, ey, ez, bp + u2), o + Wl(ex, ey, ez, tp + u2), o + Wl(ex, ey, ez, tp - u2), 120, 78, 38);
        float[] cs = { 0.12f, 0.55f, 0.92f };
        for (int k = 0; k < cs.Length; k++) Sph(o + Wl(ex, ey, ez, bp + d * (pl * cs[k])), 0.065f, 255, 200, 55);
        // راس دهبي: كرة + رمح
        Sph(o + Wl(ex, ey, ez, tp + d * 0.02f), 0.12f, 255, 205, 60);
        Vector3 c0 = tp + d * 0.08f, q1 = new Vector3(0f, 0.07f, 0f), q2 = new Vector3(-d.Z * 0.07f, 0f, d.X * 0.07f), tip = tp + d * 0.72f;
        Vector3 a0 = o + Wl(ex, ey, ez, c0 + q1), a1 = o + Wl(ex, ey, ez, c0 + q2), a2 = o + Wl(ex, ey, ez, c0 - q1), a3 = o + Wl(ex, ey, ez, c0 - q2), at = o + Wl(ex, ey, ez, tip);
        Tri2(a0, a1, at, 255, 215, 70); Tri2(a1, a2, at, 235, 180, 40); Tri2(a2, a3, at, 255, 215, 70); Tri2(a3, a0, at, 235, 180, 40);
        // العلم مثبّت على راس السارية
        if (fr == null) return;
        float s0 = pl - 0.15f, hf = 1.10f;
        float sx0, sy0, sx1, sy1;
        if (!Proj(o + Wl(ex, ey, ez, bp + d * s0), out sx0, out sy0)) return;
        if (!Proj(o + Wl(ex, ey, ez, bp + d * (s0 - hf)), out sx1, out sy1)) return;
        float hN = Math.Abs(sy1 - sy0);
        if (hN < 0.01f) return;
        int k2 = (int)(t * 10.0) % FFR + (toLeft ? FFR : 0);
        DrawSpr(fr[k2], (sx0 + sx1) / 2f, sy0 - hN * 0.15f, hN * 1.3f, FlagAsp(fr[k2]), toLeft);
    }
    readonly Dictionary<string, float> AspC = new Dictionary<string, float>();
    float FlagAsp(string file)
    {
        float a;
        if (AspC.TryGetValue(file, out a)) return a;
        a = 1.5f / 1.3f;
        try { using (Bitmap b = new Bitmap(file)) a = (float)b.Width / b.Height; } catch { }
        AspC[file] = a; return a;
    }

    // =====================================================================
    //  سباق المطار (F6 ← 3) - نسخة 2
    //  حلبة مضغوطة بتنفحص ضد البنايات قبل ما تبدأ، 6 كاميرات + مخرج تلقائي، عداد سرعة، صوت محركات، ديكور وجمهور، متسابقين تجريبيين
    // =====================================================================
    class Rider
    {
        public string Key, Name, Id; public Vehicle V; public Ped D, Hlp;
        public double S, FinT, BoostT, TurboT, HitT, HelpT, HelpHitT, HopT, NextLane;
        public float Lat, LatT, Base, Ph, Rz, Hd, GridS, GridLat, Spd; public Vector3 Pos;
        public bool Fin, Boosting; public int Rank; public Rider Victim;
    }
    class DJ { public string M; public Vector3 P; public float H; public int K; }
    static readonly string[] RSkins = { "a_m_y_motox_01", "a_m_y_motox_02", "a_m_y_skater_01", "a_m_y_hipster_01", "a_m_y_vinewood_01", "a_f_y_hipster_01", "a_f_y_vinewood_01", "a_f_y_fitness_01", "a_m_y_beach_01", "a_m_y_runner_01", "a_m_y_genstreet_01", "a_m_y_stbla_01" };
    static readonly string[] RBikes = { "bati", "bati2", "akuma", "hakuchou", "double", "nemesis", "ruffian", "carbonrs", "pcj", "vader" };
    readonly List<Rider> RRiders = new List<Rider>();
    readonly Dictionary<string, string[]> RNext = new Dictionary<string, string[]>();
    int RS;                                   // 0 مطفي، 1 انتظار، 2 عد تنازلي، 3 سباق، 4 فوز، 5 فحص وبناء الحلبة
    int RLaps = 3, RMax = 30, RLobbyBase = 180, RView = 2, RCam; bool RCamOn, RCamInit;
    bool RAutoCam = true; double RNextCut; float RFov = 60f;
    DateTime RLobbyEnd, RCdEnd;
    Vector3 RA = new Vector3(-1336f, -3044f, 13.9f); float RH = 60f; int RSide = -1;
    const float RLeg = 340f, RRad = 16f, RW = 7.5f;
    static readonly double RL = 2 * 340.0 + 2 * Math.PI * 16.0;
    bool RFocusSet; Vector3 RCamP, RCamT; Rider RFocus, RWin; double RFinT; bool RFinSet, RWasHidden;
    readonly List<Vector3> RDP = new List<Vector3>(); readonly List<float> RDH = new List<float>(), RDZ = new List<float>();
    float RStartZ = float.NaN; DateTime RGoShow = DateTime.MinValue;
    static double Tn() { return (DateTime.Now - T0).TotalSeconds; }
    // فحص موقع الحلبة
    readonly List<Vector3> RSP = new List<Vector3>(); readonly List<float> RSH = new List<float>();
    int RScanN, RScanBestN; double RScanT, RScanStart; float RScanBest, RScanBad, RScanUnk, RScanTot;
    // ديكور وجمهور
    readonly Queue<DJ> RDjobs = new Queue<DJ>(); readonly List<Entity> RDecor = new List<Entity>();
    // كاميرا
    bool RTsSet; Vector3 RTsP; double RTsS; int RLastCd = -1, RTestN;
    static readonly string[] RViewName = { "", "CHASE", "RIDER VIEW", "SIDE", "FRONT", "AIR", "TRACKSIDE" };

    void RLoad() { try { string f = Path.Combine(Dir, "race.txt"); if (File.Exists(f)) { string[] s = File.ReadAllText(f).Split(','); RA = new Vector3(float.Parse(s[0], CultureInfo.InvariantCulture), float.Parse(s[1], CultureInfo.InvariantCulture), float.Parse(s[2], CultureInfo.InvariantCulture)); RH = float.Parse(s[3], CultureInfo.InvariantCulture); RSide = int.Parse(s[4]); } } catch { } }
    void RSave() { try { File.WriteAllText(Path.Combine(Dir, "race.txt"), RA.X.ToString(CultureInfo.InvariantCulture) + "," + RA.Y.ToString(CultureInfo.InvariantCulture) + "," + RA.Z.ToString(CultureInfo.InvariantCulture) + "," + RH.ToString(CultureInfo.InvariantCulture) + "," + RSide); } catch { } }

    // مركز الحلبة: RA نقطة بنص المدرج، والحلبة بتنرسم حواليها (خطين متوازيين)
    Vector3 RBase() { return RA - RRight(RH) * (RSide * RRad); }
    // نقطة على الحلبة (بيضاوية صغيرة: خط مستقيم، دورة، خط راجع، دورة) حسب المسافة s. قبل خط البداية (s سالب) = خط مستقيم لصف المتسابقين
    void RPath(double s, out Vector3 pos, out float heading)
    {
        double hr = RH * Math.PI / 180.0;
        Vector3 f0 = new Vector3((float)(-Math.Sin(hr)), (float)Math.Cos(hr), 0f), r0 = new Vector3((float)Math.Cos(hr), (float)Math.Sin(hr), 0f);
        Vector3 B = RBase();
        if (s < 0 && s > -260.0) { pos = B + f0 * (float)s; heading = Head(f0); return; }
        double Lp = RL; s = s % Lp; if (s < 0) s += Lp;
        double arc = Math.PI * RRad; Vector3 tg;
        if (s < RLeg) { pos = B + f0 * (float)s; tg = f0; }
        else if (s < RLeg + arc)
        {
            double th = (s - RLeg) / RRad; Vector3 c1 = B + f0 * RLeg + r0 * (RSide * RRad);
            pos = c1 + (r0 * (float)(-RSide * Math.Cos(th)) + f0 * (float)Math.Sin(th)) * RRad;
            tg = r0 * (float)(RSide * Math.Sin(th)) + f0 * (float)Math.Cos(th);
        }
        else if (s < 2 * RLeg + arc)
        {
            double d = s - RLeg - arc; pos = B + f0 * RLeg + r0 * (RSide * 2f * RRad) - f0 * (float)d; tg = f0 * -1f;
        }
        else
        {
            double th = (s - 2 * RLeg - arc) / RRad; Vector3 c2 = B + r0 * (RSide * RRad);
            pos = c2 + (r0 * (float)(RSide * Math.Cos(th)) - f0 * (float)Math.Sin(th)) * RRad;
            tg = r0 * (float)(-RSide * Math.Sin(th)) - f0 * (float)Math.Cos(th);
        }
        heading = Head(tg);
    }
    Vector3 RRight(float h) { double r = h * Math.PI / 180.0; return new Vector3((float)Math.Cos(r), (float)Math.Sin(r), 0f); }
    Vector3 RFwd(float h) { double r = h * Math.PI / 180.0; return new Vector3((float)(-Math.Sin(r)), (float)Math.Cos(r), 0f); }
    bool Gz(float x, float y, float zref, out float z)
    {
        OutputArgument o = new OutputArgument();
        bool ok = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, zref + 8f, o, false, false);
        z = ok ? o.GetResult<float>() : zref; return ok;
    }
    void RBuildDash()
    {
        RDP.Clear(); RDH.Clear(); RDZ.Clear(); RStartZ = float.NaN;
        for (double s = 0; s < RL; s += 6.0)
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector3 p; float h; RPath(s, out p, out h);
                RDP.Add(p + RRight(h) * (sd * RW)); RDH.Add(h); RDZ.Add(float.NaN);
            }
    }

    // ---------------- فحص الموقع: لازم الحلبة تكون على أرض مسطحة وفاضية (مدرج) مو فوق/جوا بنايات ----------------
    void RBuildSites()
    {
        RSP.Clear(); RSH.Clear();
        RSP.Add(RA); RSH.Add(RH);
        Vector3 f0 = RFwd(RH);
        float[] sh = { 380f, -380f, 760f, -760f };
        foreach (float d in sh) { RSP.Add(RA + f0 * d); RSH.Add(RH); }
        float[] hh = { 115f, 25f, 205f, 295f };
        foreach (float h in hh) { RSP.Add(new Vector3(2121.7f, 4805.1f, 41.2f)); RSH.Add(h); }
        float[] h2 = { 105f, 15f, 195f, 285f };
        foreach (float h in h2) { RSP.Add(new Vector3(1747.0f, 3273.7f, 41.1f)); RSH.Add(h); }
    }
    bool RProbe(float x, float y, float zref, out float z)
    {
        OutputArgument o = new OutputArgument();
        bool ok = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, zref + 30f, o, false, false);
        z = ok ? o.GetResult<float>() : zref; return ok;
    }
    // بيرجع درجة: 0 = ممتاز. كل نقطة مرتفعة (بناية/سقف/جدار) أو غير محمّلة بتزيد الدرجة
    float RValidate(Vector3 a, float h)
    {
        RA = a; RH = h; RBuildDash();
        float z0; bool okc = RProbe(RA.X, RA.Y, RA.Z, out z0);
        if (!okc) z0 = RA.Z;
        int bad = 0, unk = 0, tot = 0;
        for (int i = 0; i < RDP.Count; i++)
        {
            Vector3 c = RDP[i]; float z; tot++;
            if (!RProbe(c.X, c.Y, z0, out z)) { unk++; continue; }
            RDZ[i] = z; if (Math.Abs(z - z0) > 2.0f) bad++;
        }
        for (double s = -100.0; s < RL; s += 9.0)
            for (int sd = -1; sd <= 1; sd++)
            {
                Vector3 p; float hd; RPath(s, out p, out hd); p = p + RRight(hd) * (sd * 5f); float z; tot++;
                if (!RProbe(p.X, p.Y, z0, out z)) { unk++; continue; }
                if (Math.Abs(z - z0) > 2.0f) bad++;
            }
        RScanBad = bad; RScanUnk = unk; RScanTot = tot;
        return bad * 5f + unk * 0.4f;
    }
    void RScanGo(int n)
    {
        RScanN = n; RScanT = Tn();
        Vector3 c = RSP[n] + RFwd(RSH[n]) * (RLeg / 2f);
        Ped p = P; p.IsPositionFrozen = false;
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, p.Handle, c.X, c.Y, c.Z + 1f, false, false, true);
        p.IsPositionFrozen = true;
    }
    void RScanTick()
    {
        double now = Tn();
        Vector3 a = RSP[RScanN]; float h = RSH[RScanN]; Vector3 f0 = RFwd(h); Vector3 c = a + f0 * (RLeg / 2f);
        for (int i = 0; i < 6; i++) { Vector3 q = a + f0 * (i * RLeg / 5f); Function.Call(Hash.REQUEST_COLLISION_AT_COORD, q.X, q.Y, q.Z); }
        Function.Call(Hash.SET_FOCUS_POS_AND_VEL, c.X, c.Y, c.Z, 0f, 0f, 0f);
        Txt("BUILDING THE ARENA...", 0.5f, 0.46f, 1.0f, 255, 225, 40);
        if (now - RScanT < 2.2) return;
        float sc = RValidate(a, h);
        bool perfect = RScanBad < 1f && RScanUnk <= 0.2f * RScanTot;
        if (perfect) RScanBestN = RScanN;
        else if (sc < RScanBest) { RScanBest = sc; RScanBestN = RScanN; }
        bool last = RScanN >= RSP.Count - 1 || now - RScanStart > 20.0;
        if (perfect || last)
        {
            if (!perfect) { RA = RSP[RScanBestN]; RH = RSH[RScanBestN]; RBuildDash(); }
            RFinishEnter();
        }
        else RScanGo(RScanN + 1);
    }

    // ---------------- دخول/خروج وضع السباق ----------------
    void REnter()
    {
        RStop(); PkClear(); MtOn = false; PkOn = false; ModeChosen = true;
        RLoad();
        Ped p = P;
        if (p.IsInVehicle()) { p.Task.LeaveVehicle(); }
        p.IsInvincible = true; p.IsVisible = false; RWasHidden = true;
        Function.Call(Hash.SET_MAX_WANTED_LEVEL, 0); Game.Player.WantedLevel = 0;
        RFocus = null; RFocusSet = false; RWin = null; RFinSet = false; RCamInit = false; RTsSet = false;
        RBuildSites(); RScanBestN = 0; RScanBest = 1e9f; RScanStart = Tn();
        RS = 5;
        Function.Call(Hash.DO_SCREEN_FADE_OUT, 300);
        RScanGo(0);
        try { Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "scr_indep_fireworks"); } catch { }
        EngMake();
    }
    void RFinishEnter()
    {
        RSave();
        Vector3 b = RBase(); Ped p = P;
        p.IsPositionFrozen = false;
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, p.Handle, b.X, b.Y, b.Z + 1f, false, false, true);
        p.IsPositionFrozen = true;
        Function.Call(Hash.CLEAR_AREA_OF_VEHICLES, b.X, b.Y, b.Z, 450f, false, false, false, false, false);
        Function.Call(Hash.CLEAR_AREA_OF_PEDS, b.X, b.Y, b.Z, 450f, 1);
        RS = 1; RLobbyEnd = DateTime.Now.AddSeconds(RLobbyBase); RCamInit = false; RStartZ = float.NaN;
        RCamMake(); RBuildDecor(); EngStart();
        foreach (KeyValuePair<string, string[]> kv in new List<KeyValuePair<string, string[]>>(RNext)) { if (RRiders.Count < RMax) RSpawn(kv.Key, kv.Value[0], kv.Value[1]); }
        RNext.Clear();
        Function.Call(Hash.DO_SCREEN_FADE_IN, 500);
        Sub("~y~RACE: " + RLaps + " laps - G start / H +1 min / C auto cam / T test rider / F8 flip");
    }
    void RClearRiders()
    {
        foreach (Rider r in RRiders)
        {
            try { if (Ok(r.Hlp)) r.Hlp.Delete(); } catch { }
            try { if (Ok(r.D)) r.D.Delete(); } catch { }
            try { if (Ok(r.V)) r.V.Delete(); } catch { }
        }
        RRiders.Clear(); RFocus = null;
    }
    void RCamMake()
    {
        if (RCamOn) return;
        RCam = Function.Call<int>(Hash.CREATE_CAM, "DEFAULT_SCRIPTED_CAMERA", true);
        Function.Call(Hash.SET_CAM_FOV, RCam, 58f);
        Function.Call(Hash.SET_CAM_ACTIVE, RCam, true);
        Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false, 0);
        RCamOn = true; RCamInit = false;
    }
    void RStop()
    {
        if (RS == 0 && !RCamOn) return;
        RClearRiders(); RNext.Clear(); RS = 0;
        RDecorClear(); EngStop();
        if (RCamOn)
        {
            Function.Call(Hash.RENDER_SCRIPT_CAMS, false, false, 0, true, false, 0);
            Function.Call(Hash.DESTROY_CAM, RCam, false); RCamOn = false;
        }
        Function.Call(Hash.CLEAR_FOCUS);
        if (RWasHidden) { RWasHidden = false; Ped p = P; p.IsVisible = true; p.IsPositionFrozen = false; p.IsInvincible = false; Function.Call(Hash.SET_MAX_WANTED_LEVEL, 5); Function.Call(Hash.DO_SCREEN_FADE_IN, 200); }
    }
    void RCamSet(Vector3 pos, Vector3 look, float k)
    {
        if (!RCamInit || k >= 1f) { RCamP = pos; RCamT = look; RCamInit = true; }
        else { RCamP = RCamP + (pos - RCamP) * k; RCamT = RCamT + (look - RCamT) * k; }
        Function.Call(Hash.SET_CAM_COORD, RCam, RCamP.X, RCamP.Y, RCamP.Z);
        Function.Call(Hash.POINT_CAM_AT_COORD, RCam, RCamT.X, RCamT.Y, RCamT.Z);
        Function.Call(Hash.SET_FOCUS_POS_AND_VEL, RCamP.X, RCamP.Y, RCamP.Z, 0f, 0f, 0f);
    }

    // ---------------- المتسابقين ----------------
    string RKey(Dictionary<string, string> c, out string name)
    {
        string u = Get(c, "u"), id = Get(c, "id"); name = u != "" ? u : id;
        if (u == "" && id == "") { name = "TEST"; return "test"; }
        return id != "" ? Clean(id) : Clean(u);
    }
    Rider RFind(string key) { foreach (Rider r in RRiders) if (r.Key == key) return r; return null; }
    Rider RAuto(Dictionary<string, string> c)
    {
        if (RS == 0) return null;
        string nm; string key = RKey(c, out nm);
        Rider r = RFind(key); if (r != null) return r;
        if (RS >= 3) { RNext[key] = new string[] { nm, Get(c, "id") }; return null; }
        if (RRiders.Count >= RMax) return null;
        return RSpawn(key, nm, Get(c, "id"));
    }
    void RProtect(Vehicle v, Ped d)
    {
        Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, v.Handle, true, true);
        Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, d.Handle, true, true);
        v.IsInvincible = true; d.IsInvincible = true;
        Function.Call(Hash.SET_ENTITY_PROOFS, v.Handle, true, true, true, true, true, true, true, true);
        Function.Call(Hash.SET_VEHICLE_STRONG, v.Handle, true);
        Function.Call(Hash.SET_VEHICLE_TYRES_CAN_BURST, v.Handle, false);
        Function.Call(Hash.SET_VEHICLE_CAN_BE_VISIBLY_DAMAGED, v.Handle, false);
        Function.Call(Hash.SET_VEHICLE_ENGINE_CAN_DEGRADE, v.Handle, false);
        Function.Call(Hash.SET_DISABLE_VEHICLE_PETROL_TANK_FIRES, v.Handle, true);
        Function.Call(Hash.SET_VEHICLE_EXPLODES_ON_HIGH_EXPLOSION_DAMAGE, v.Handle, false);
        Function.Call(Hash.SET_PED_CAN_BE_KNOCKED_OFF_VEHICLE, d.Handle, 1);
        Function.Call(Hash.SET_PED_CAN_RAGDOLL, d.Handle, false);
        Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, d.Handle, true);
        Function.Call(Hash.SET_PED_CONFIG_FLAG, d.Handle, 32, false);
        Function.Call(Hash.SET_PED_HELMET, d.Handle, true);
    }
    void RUnprotect(Rider r)
    {
        try
        {
            if (Ok(r.V)) { r.V.IsInvincible = false; Function.Call(Hash.SET_ENTITY_PROOFS, r.V.Handle, false, false, false, false, false, false, false, false); Function.Call(Hash.SET_VEHICLE_EXPLODES_ON_HIGH_EXPLOSION_DAMAGE, r.V.Handle, true); }
            if (Ok(r.D)) { r.D.IsInvincible = false; Function.Call(Hash.SET_PED_CAN_RAGDOLL, r.D.Handle, true); }
        }
        catch { }
    }
    Rider RSpawn(string key, string name, string id)
    {
        int idx = RRiders.Count;
        Rider r = new Rider(); r.Key = key; r.Name = name; r.Id = Clean(id != "" ? id : key);
        r.GridS = -(6 + 7 * (idx / 2)); r.GridLat = (idx % 2 == 0 ? -1f : 1f) * 2.4f;
        Vector3 pos; float h; RPath(r.GridS, out pos, out h);
        pos = pos + RRight(h) * r.GridLat; float gz; Gz(pos.X, pos.Y, RA.Z, out gz); r.Rz = gz;
        Vehicle v = null; Ped d = null;
        try
        {
            for (int i = 0; i < 6 && v == null; i++)
            {
                Model vm = new Model(RBikes[R.Next(RBikes.Length)]);
                if (!vm.IsValid) continue; vm.Request(3000);
                v = World.CreateVehicle(vm, new Vector3(pos.X, pos.Y, gz + 0.6f), h); vm.MarkAsNoLongerNeeded();
            }
            for (int i = 0; i < 6 && d == null; i++)
            {
                Model pm = new Model(RSkins[R.Next(RSkins.Length)]);
                if (!pm.IsValid) continue; pm.Request(3000);
                d = World.CreatePed(pm, pos); pm.MarkAsNoLongerNeeded();
            }
            if (v == null || d == null) { if (v != null) v.Delete(); if (d != null) d.Delete(); return null; }
            d.SetIntoVehicle(v, VehicleSeat.Driver);
            RProtect(v, d);
            Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, v.Handle, R.Next(40, 256), R.Next(40, 256), R.Next(40, 256));
            Function.Call(Hash.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR, v.Handle, R.Next(0, 256), R.Next(0, 256), R.Next(0, 256));
            Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, true, true, false);
        }
        catch { try { if (v != null) v.Delete(); if (d != null) d.Delete(); } catch { } return null; }
        r.V = v; r.D = d; r.Base = Rf(38f, 44f); r.Ph = Rf(0f, 6.28f); r.Pos = pos; r.Hd = h; r.Lat = r.GridLat; r.LatT = r.GridLat; r.S = r.GridS;
        RRiders.Add(r);
        if (RFocus == null) RFocus = r;
        return r;
    }
    void RRank()
    {
        List<Rider> o = new List<Rider>(RRiders);
        o.Sort(delegate(Rider a, Rider b) { double ka = a.Fin ? 1e9 - a.FinT : a.S, kb = b.Fin ? 1e9 - b.FinT : b.S; return kb.CompareTo(ka); });
        for (int i = 0; i < o.Count; i++) o[i].Rank = i + 1;
        RSorted = o;
    }
    List<Rider> RSorted = new List<Rider>();

    void RGo()
    {
        if (RS != 1) return;
        if (RRiders.Count == 0) { Sub("~r~No riders yet"); RLobbyEnd = DateTime.Now.AddSeconds(30); return; }
        RS = 2; RCdEnd = DateTime.Now.AddSeconds(4);
    }


    // ---------------- صوت محركات + صافرات (مصنّعة داخل السكربت، بتشتغل عن طريق winmm) ----------------
    [System.Runtime.InteropServices.DllImport("winmm.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
    static extern int mciSendString(string cmd, StringBuilder ret, int retLen, IntPtr hwnd);
    static readonly int[] EngHz = { 36, 54, 76, 104, 144 };
    readonly string[] EngF = new string[5]; readonly int[] EngLast = new int[] { -1, -1, -1, -1, -1 };
    bool EngInit, EngOn, EngMci; SoundPlayer EngSp; string BeepF, GoF;
    static void WriteWav(string path, short[] s, int rate)
    {
        using (FileStream fs = new FileStream(path, FileMode.Create))
        using (BinaryWriter w = new BinaryWriter(fs))
        {
            int dl = s.Length * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + dl); w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(dl);
            for (int i = 0; i < s.Length; i++) w.Write(s[i]);
        }
    }
    void EngMake()
    {
        if (EngInit) return; EngInit = true;
        try
        {
            int rate = 22050;
            for (int k = 0; k < 5; k++)
            {
                string f = Path.Combine(Dir, "asm_eng" + k + ".wav"); EngF[k] = f;
                int n = rate * 2; short[] smp = new short[n]; int f0 = EngHz[k]; Random nr = new Random(11 + k);
                for (int i = 0; i < n; i++)
                {
                    double t = (double)i / rate, ph = 2.0 * Math.PI * f0 * t;
                    double v = Math.Sin(ph) * 0.55 + Math.Sin(2 * ph) * 0.34 + Math.Sin(3 * ph) * 0.24 + Math.Sin(5 * ph) * 0.12 + Math.Sin(7 * ph) * 0.06 + (nr.NextDouble() - 0.5) * 0.10;
                    double am = 0.74 + 0.26 * Math.Sin(2.0 * Math.PI * (f0 / 2) * t);
                    v = Math.Tanh(v * 1.7) * am;
                    smp[i] = (short)(v * 11000);
                }
                WriteWav(f, smp, rate);
            }
            BeepF = Path.Combine(Dir, "asm_beep.wav"); GoF = Path.Combine(Dir, "asm_go.wav");
            for (int b = 0; b < 2; b++)
            {
                double fr = b == 0 ? 880.0 : 1320.0, dur = b == 0 ? 0.20 : 0.75; int n = (int)(rate * dur); short[] sm = new short[n];
                for (int i = 0; i < n; i++) { double t = (double)i / rate; double env = Math.Min(1.0, t * 60.0) * Math.Min(1.0, (dur - t) * 25.0); sm[i] = (short)(Math.Sin(2.0 * Math.PI * fr * t) * env * 14000); }
                WriteWav(b == 0 ? BeepF : GoF, sm, rate);
            }
        }
        catch { EngInit = false; }
    }
    void EngStart()
    {
        if (EngOn || !EngInit) return; EngOn = true; EngMci = true;
        try
        {
            for (int k = 0; k < 5; k++)
            {
                mciSendString("close asmeng" + k, null, 0, IntPtr.Zero);
                int r1 = mciSendString("open \"" + EngF[k] + "\" type mpegvideo alias asmeng" + k, null, 0, IntPtr.Zero);
                if (r1 != 0) { EngMci = false; break; }
                mciSendString("setaudio asmeng" + k + " volume to 0", null, 0, IntPtr.Zero);
                mciSendString("play asmeng" + k + " repeat", null, 0, IntPtr.Zero);
                EngLast[k] = 0;
            }
        }
        catch { EngMci = false; }
        if (!EngMci) { try { for (int k = 0; k < 5; k++) mciSendString("close asmeng" + k, null, 0, IntPtr.Zero); } catch { } try { EngSp = new SoundPlayer(EngF[2]); EngSp.PlayLooping(); } catch { } }
    }
    void EngStop()
    {
        if (!EngOn) return; EngOn = false;
        try { if (EngMci) for (int k = 0; k < 5; k++) { mciSendString("stop asmeng" + k, null, 0, IntPtr.Zero); mciSendString("close asmeng" + k, null, 0, IntPtr.Zero); EngLast[k] = -1; } } catch { }
        try { if (EngSp != null) { EngSp.Stop(); EngSp = null; } } catch { }
    }
    void EngVol(float master, float x)
    {
        if (!EngOn || !EngMci) return;
        float pos = Math.Max(0f, Math.Min(1f, x)) * 4f;
        for (int k = 0; k < 5; k++)
        {
            float w = Math.Max(0f, 1f - Math.Abs(pos - k));
            int v = (int)(Math.Max(0f, Math.Min(1f, master)) * w * 1000f);
            if (v != EngLast[k]) { EngLast[k] = v; try { mciSendString("setaudio asmeng" + k + " volume to " + v, null, 0, IntPtr.Zero); } catch { } }
        }
    }
    void RBeep(bool go)
    {
        try { string f = go ? GoF : BeepF; if (f != null && File.Exists(f)) { SoundPlayer sp = new SoundPlayer(f); sp.Play(); } } catch { }
    }

    // ---------------- ديكور وجمهور (بيتبنوا تدريجي عشان ما يعلق اللعب) ----------------
    static readonly string[] RCrowd = { "a_m_y_beach_01", "a_f_y_beach_01", "a_m_y_hipster_01", "a_f_y_hipster_01", "a_m_y_vinewood_01", "a_f_y_vinewood_01", "a_m_y_skater_01", "a_f_y_fitness_01", "a_m_y_genstreet_01", "a_m_y_runner_01" };
    DJ Job(string m, Vector3 p, float h, int k) { DJ j = new DJ(); j.M = m; j.P = p; j.H = h; j.K = k; return j; }
    void RBuildDecor()
    {
        RDecorClear();
        // أقماع على جنبين الحلبة
        for (double s = 10; s < RL; s += 12.0)
        {
            Vector3 p; float h; RPath(s, out p, out h); Vector3 rt = RRight(h);
            RDjobs.Enqueue(Job("prop_roadcone02a", p + rt * (RW + 1.1f), h, 0));
            RDjobs.Enqueue(Job("prop_roadcone02a", p - rt * (RW + 1.1f), h, 0));
        }
        // أعمدة إضاءة وأعلام
        for (double s = 20; s < RL; s += 70.0)
        {
            Vector3 p; float h; RPath(s, out p, out h); Vector3 rt = RRight(h);
            RDjobs.Enqueue(Job("prop_worklight_03a", p + rt * (RW + 6f), h, 0));
            RDjobs.Enqueue(Job("prop_worklight_03a", p - rt * (RW + 6f), h + 180f, 0));
        }
        for (int i = 0; i < 8; i++)
        {
            Vector3 p; float h; RPath(-8.0 + i * 6.0 - 40.0, out p, out h); Vector3 rt = RRight(h);
            RDjobs.Enqueue(Job("prop_beachflag_01", p + rt * (RW + 3f), h, 0));
            RDjobs.Enqueue(Job("prop_beachflag_01", p - rt * (RW + 3f), h, 0));
        }
        // جمهور بيشجع (على جنبين خط البداية)
        for (int i = 0; i < 28; i++)
        {
            double s = Rf(-70f, 110f); Vector3 p; float h; RPath(s, out p, out h); Vector3 rt = RRight(h);
            int sd = (i % 2 == 0) ? -1 : 1; float off = RW + 9f + Rf(0f, 6f);
            Vector3 pos = p + rt * (sd * off); Vector3 to = p - pos;
            RDjobs.Enqueue(Job(RCrowd[R.Next(RCrowd.Length)], pos, Head(to), 2));
        }
    }
    void RDecorPump()
    {
        int n = 0;
        while (RDjobs.Count > 0 && n < 3)
        {
            DJ j = RDjobs.Dequeue(); n++;
            try
            {
                float gz; if (!RProbe(j.P.X, j.P.Y, RA.Z, out gz)) continue;
                if (Math.Abs(gz - RA.Z) > 3f) continue;
                Model md = new Model(j.M); if (!md.IsValid) continue; md.Request(2000);
                if (j.K == 2)
                {
                    Ped pd = World.CreatePed(md, new Vector3(j.P.X, j.P.Y, gz + 1f)); md.MarkAsNoLongerNeeded();
                    if (pd == null) continue;
                    pd.Heading = j.H;
                    Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, pd.Handle, true, true);
                    pd.IsInvincible = true; Function.Call(Hash.SET_PED_CAN_RAGDOLL, pd.Handle, false);
                    Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, pd.Handle, true);
                    Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, pd.Handle, "WORLD_HUMAN_CHEERING", 0, true);
                    RDecor.Add(pd);
                }
                else
                {
                    Prop pr = World.CreateProp(md, new Vector3(j.P.X, j.P.Y, gz), false, true); md.MarkAsNoLongerNeeded();
                    if (pr == null) continue;
                    pr.Heading = j.H;
                    Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, pr.Handle, true, true);
                    pr.IsPositionFrozen = true;
                    RDecor.Add(pr);
                }
            }
            catch { }
        }
    }
    void RDecorClear()
    {
        RDjobs.Clear();
        foreach (Entity e in RDecor) { try { if (Ok(e)) e.Delete(); } catch { } }
        RDecor.Clear();
    }
    void RFire(Vector3 c)
    {
        try
        {
            string[] fx = { "scr_indep_firework_trailburst", "scr_indep_firework_starburst", "scr_indep_firework_shotburst" };
            Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "scr_indep_fireworks");
            Function.Call(Hash.USE_PARTICLE_FX_ASSET, "scr_indep_fireworks");
            Function.Call(Hash.START_PARTICLE_FX_NON_LOOPED_AT_COORD, fx[R.Next(fx.Length)], c.X, c.Y, c.Z, 0f, 0f, 0f, 1.5f, false, false, false);
        }
        catch { }
    }

    // ---------------- متسابقين تجريبيين (مفتاح T / Y أو من الصفحة) ----------------
    void RTest(int n)
    {
        if (RS == 0) return;
        for (int i = 0; i < n; i++)
        {
            RTestN++; string key = "test" + RTestN, nm = "TEST " + RTestN;
            if (RS >= 3) { RNext[key] = new string[] { nm, key }; continue; }
            if (RRiders.Count >= RMax) break;
            RSpawn(key, nm, key);
        }
    }

    void RMoveAll(float dt, double now)
    {
        RRank();
        double leader = -1e9; foreach (Rider r in RRiders) if (r.S > leader) leader = r.S;
        double arcL = Math.PI * RRad;
        foreach (Rider r in RRiders)
        {
            if (!Ok(r.V) || !Ok(r.D)) continue;
            float speed = 0f;
            if (RS == 3 && !r.Fin)
            {
                bool turn = false;
                if (r.S >= 0)
                {
                    double sm = r.S % RL;
                    turn = (sm > RLeg - 12 && sm < RLeg + arcL + 12) || sm > RL - arcL - 12 || (r.S >= RL && sm < 12);
                }
                float v = r.Base * (1f + 0.06f * (float)Math.Sin(now * 0.8 + r.Ph));
                if (turn) v *= 0.74f;
                if (now < r.BoostT) v *= 1.45f;
                if (now < r.TurboT) v *= 1.9f;
                if (now < r.HitT) v *= 0.42f;
                if (r.Rank > 1) v *= 1f + (float)Math.Min(0.10, (leader - r.S) * 0.0004);
                bool hop = now < r.HopT; if (hop) v += 11f;
                speed = v; r.S += v * dt;
                if (r.S >= RLaps * RL) { r.S = RLaps * RL; r.Fin = true; r.FinT = now; if (RWin == null) { RWin = r; RFinale(r); } }
                bool boosting = now < r.BoostT || now < r.TurboT;
                if (boosting != r.Boosting) { r.Boosting = boosting; try { Function.Call(Hash.SET_VEHICLE_BOOST_ACTIVE, r.V.Handle, boosting); } catch { } }
                // تغيير الخط + تفادي اللي قدامه
                if (now > r.NextLane) { r.NextLane = now + Rf(1.5f, 3.5f); r.LatT = Rf(-5.5f, 5.5f); }
                foreach (Rider o in RRiders)
                {
                    if (o == r) continue;
                    double ds = o.S - r.S;
                    if (ds > 0 && ds < 9 && Math.Abs(o.Lat - r.Lat) < 2.4f) { r.LatT = o.Lat + (o.Lat > 0 ? -3.4f : 3.4f); r.NextLane = now + 1.2; }
                }
                r.LatT = Math.Max(-6f, Math.Min(6f, r.LatT));
                float dl = r.LatT - r.Lat; float mx = 4f * dt; r.Lat += Math.Max(-mx, Math.Min(mx, dl));
                // مساعد بيطخ اللي وراه
                if (now < r.HelpT && r.Victim != null && Math.Abs(r.Victim.S - r.S) < 45) r.Victim.HitT = Math.Max(r.Victim.HitT, now + 0.6);
            }
            else if (RS < 3) { r.S = r.GridS; r.Lat = r.GridLat; }
            r.Spd = speed;
            Vector3 pos; float h; RPath(r.S, out pos, out h);
            Vector3 rt = RRight(h), fw = RFwd(h);
            pos = pos + rt * r.Lat;
            if (Fr % 3 == (r.Rank % 3) && r.Pos.DistanceTo(RCamP) < 160f) { float gz; if (Gz(pos.X, pos.Y, r.Rz, out gz)) r.Rz = gz; }
            float z = r.Rz + 0.6f;
            if (now < r.HopT) { double t = 1.0 - (r.HopT - now) / 0.9; z += 2.4f * (float)Math.Sin(Math.PI * Math.Max(0, Math.Min(1, t))); }
            r.Pos = pos; r.Hd = h;
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, r.V.Handle, pos.X, pos.Y, z, false, false, false);
            Function.Call(Hash.SET_ENTITY_ROTATION, r.V.Handle, 0f, 0f, h, 2, true);
            Function.Call(Hash.SET_ENTITY_VELOCITY, r.V.Handle, fw.X * speed, fw.Y * speed, 0f);
        }
        // ما في تصادم بين المتسابقين
        for (int i = 0; i < RSorted.Count; i++)
            for (int j = i + 1; j < Math.Min(RSorted.Count, i + 4); j++)
                if (Ok(RSorted[i].V) && Ok(RSorted[j].V)) Function.Call(Hash.SET_ENTITY_NO_COLLISION_ENTITY, RSorted[i].V.Handle, RSorted[j].V.Handle, true);
        // مساعدين انتهوا
        foreach (Rider r in RRiders) if (r.Hlp != null && now > r.HelpT) { try { if (Ok(r.Hlp)) { SmokeAtPos(r.Hlp.Position, 2f); r.Hlp.Delete(); } } catch { } r.Hlp = null; }
    }

    // ---------------- تخريبات السباق ----------------
    void RAct(string a, Dictionary<string, string> c)
    {
        if (RS == 0) { Sub("~y~Race is off (F6 then 4)"); return; }
        Rider r = RAuto(c);
        if (a == "race_join") return;
        if (r == null || RS != 3 || r.Fin) return;
        double now = Tn(); int secs = Du(c, 8);
        if (a == "race_boost") r.BoostT = Math.Max(r.BoostT, now) + Math.Min(40, secs);
        else if (a == "race_turbo") r.TurboT = Math.Max(r.TurboT, now) + Math.Min(25, Math.Max(3, secs / 2));
        else if (a == "race_jump") r.HopT = now + 0.9;
        else if (a == "race_rocket")
        {
            Rider tg = null; foreach (Rider o in RRiders) if (o.Rank == r.Rank - 1) tg = o;
            if (tg == null || !Ok(tg.V) || !Ok(r.V)) return;
            Vector3 fw = RFwd(r.Hd), a0 = r.V.Position + fw * 2.5f + new Vector3(0f, 0f, 1.1f), b0 = tg.V.Position + new Vector3(0f, 0f, 0.5f);
            try { Function.Call(Hash.REQUEST_WEAPON_ASSET, Hs("weapon_rpg"), 31, 0); Function.Call(Hash.SHOOT_SINGLE_BULLET_BETWEEN_COORDS, a0.X, a0.Y, a0.Z, b0.X, b0.Y, b0.Z, 100, true, Hs("weapon_rpg"), r.D.Handle, true, false, 90f); } catch { }
            Rider victim = tg;
            After(450, delegate { if (Ok(victim.V)) { Function.Call(Hash.ADD_EXPLOSION, victim.V.Position.X, victim.V.Position.Y, victim.V.Position.Z, 4, 1f, true, false, 1f, true); victim.HitT = Tn() + 2.8; } });
        }
        else if (a == "race_helper")
        {
            if (r.Hlp != null) { r.HelpT = now + 12; return; }
            try
            {
                Model hm = new Model("a_m_y_motox_02"); hm.Request(3000);
                Ped h = World.CreatePed(hm, r.V.Position); hm.MarkAsNoLongerNeeded();
                if (h == null) return;
                h.SetIntoVehicle(r.V, VehicleSeat.Passenger);
                Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, h.Handle, true, true);
                h.IsInvincible = true; Function.Call(Hash.SET_PED_CAN_BE_KNOCKED_OFF_VEHICLE, h.Handle, 1); Function.Call(Hash.SET_PED_CAN_RAGDOLL, h.Handle, false);
                Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, h.Handle, true);
                Function.Call(Hash.GIVE_WEAPON_TO_PED, h.Handle, Hs("weapon_microsmg"), 999, false, true);
                r.Hlp = h; r.HelpT = now + Math.Max(10, Math.Min(30, secs));
                r.Victim = null; foreach (Rider o in RRiders) if (o.Rank == r.Rank + 1) r.Victim = o;
                if (r.Victim != null && Ok(r.Victim.D)) Function.Call(Hash.TASK_SHOOT_AT_ENTITY, h.Handle, r.Victim.D.Handle, 12000, unchecked((int)0xC6EE6B4C));
                else { Vector3 b = r.V.Position - RFwd(r.Hd) * 25f; Function.Call(Hash.TASK_SHOOT_AT_COORD, h.Handle, b.X, b.Y, b.Z, 12000, unchecked((int)0xC6EE6B4C)); }
            }
            catch { }
        }
    }

    // ---------------- الفوز: مشهد سينمائي ----------------
    void RFinale(Rider w)
    {
        RS = 4; RFinSet = false;
        try { Function.Call(Hash.REQUEST_ANIM_DICT, "anim@mp_player_intcelebrationmale@salute"); Function.Call(Hash.REQUEST_WEAPON_ASSET, Hs("weapon_rpg"), 31, 0); } catch { }
        Function.Call(Hash.DO_SCREEN_FADE_OUT, 500);
        After(900, delegate { RFinaleSetup(w); });
    }
    Vector3 RFBase; float RFH; Vector3 RFLine;
    void RFinaleSetup(Rider w)
    {
        float h; RPath(60.0, out RFBase, out h); RFH = h; RFBase.Z = w.Rz;
        Vector3 fw = RFwd(h), rt = RRight(h);
        List<Rider> others = new List<Rider>();
        foreach (Rider r in RSorted) if (r != w) others.Add(r);
        for (int k = 0; k < others.Count; k++)
        {
            Rider r = others[k]; if (!Ok(r.V)) continue;
            int row = k / 8, col = k % 8; int inRow = Math.Min(8, others.Count - row * 8);
            float lat = (col - (inRow - 1) / 2f) * 2.6f;
            Vector3 p = RFBase + fw * (16f + row * 4.5f) + rt * lat;
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, r.V.Handle, p.X, p.Y, RFBase.Z + 0.6f, false, false, false);
            Function.Call(Hash.SET_ENTITY_ROTATION, r.V.Handle, 0f, 0f, h + 180f, 2, true);
            Function.Call(Hash.SET_ENTITY_VELOCITY, r.V.Handle, 0f, 0f, 0f);
            r.V.IsPositionFrozen = true;
        }
        RFLine = RFBase + fw * 18f + new Vector3(0f, 0f, 0.8f);
        if (Ok(w.V) && Ok(w.D))
        {
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, w.V.Handle, RFBase.X - rt.X * 1.6f, RFBase.Y - rt.Y * 1.6f, RFBase.Z + 0.6f, false, false, false);
            Function.Call(Hash.SET_ENTITY_ROTATION, w.V.Handle, 0f, 0f, h, 2, true);
            Function.Call(Hash.SET_ENTITY_VELOCITY, w.V.Handle, 0f, 0f, 0f);
            w.V.IsPositionFrozen = true;
            Function.Call(Hash.TASK_LEAVE_VEHICLE, w.D.Handle, w.V.Handle, 16);
        }
        RFinT = Tn(); RFinSet = true;
        Function.Call(Hash.DO_SCREEN_FADE_IN, 500);
        for (int fk = 0; fk < 12; fk++) { Vector3 fc = RFBase + fw * Rf(4f, 22f) + rt * Rf(-18f, 18f) + new Vector3(0f, 0f, Rf(14f, 30f)); After(500 + fk * 850, delegate { RFire(fc); }); }
        After(700, delegate
        {
            if (!Ok(w.D)) return;
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, w.D.Handle, RFBase.X, RFBase.Y, RFBase.Z + 0.1f, false, false, false);
            w.D.Heading = h; w.D.IsPositionFrozen = false;
            Function.Call(Hash.TASK_PLAY_ANIM, w.D.Handle, "anim@mp_player_intcelebrationmale@salute", "salute", 8f, -8f, 2600, 0, 0f, false, false, false);
        });
        After(3300, delegate
        {
            if (!Ok(w.D)) return;
            Function.Call(Hash.GIVE_WEAPON_TO_PED, w.D.Handle, Hs("weapon_rpg"), 20, false, true);
            Function.Call(Hash.SET_CURRENT_PED_WEAPON, w.D.Handle, Hs("weapon_rpg"), true);
            Function.Call(Hash.TASK_AIM_GUN_AT_COORD, w.D.Handle, RFLine.X, RFLine.Y, RFLine.Z, 2600, true, false);
        });
        After(4700, delegate
        {
            if (!Ok(w.D)) return;
            Vector3 a0 = w.D.Position + RFwd(RFH) * 1.2f + new Vector3(0f, 0f, 1.3f);
            try { Function.Call(Hash.SHOOT_SINGLE_BULLET_BETWEEN_COORDS, a0.X, a0.Y, a0.Z, RFLine.X, RFLine.Y, RFLine.Z, 500, true, Hs("weapon_rpg"), w.D.Handle, true, false, 80f); } catch { }
        });
        After(5000, delegate
        {
            int n = 0;
            foreach (Rider r in others)
            {
                RUnprotect(r); Rider rr = r; int dly = 60 * n++;
                After(dly, delegate
                {
                    if (Ok(rr.V)) { rr.V.IsPositionFrozen = false; Boom(rr.V.Position, 4, 1.4f); }
                    if (Ok(rr.D)) rr.D.Kill();
                });
            }
        });
        After(11500, delegate { Function.Call(Hash.DO_SCREEN_FADE_OUT, 500); });
        After(12300, delegate
        {
            RClearRiders(); RWin = null; RFocusSet = false; RFinSet = false; RS = 1; RLobbyEnd = DateTime.Now.AddSeconds(RLobbyBase); RCamInit = false;
            foreach (KeyValuePair<string, string[]> kv in new List<KeyValuePair<string, string[]>>(RNext)) { if (RRiders.Count < RMax) RSpawn(kv.Key, kv.Value[0], kv.Value[1]); }
            RNext.Clear();
            Function.Call(Hash.DO_SCREEN_FADE_IN, 500);
        });
    }


    // ---------------- رسم الحلبة ----------------
    void RDrawTrack()
    {
        Vector3 cp = RCamOn ? RCamP : P.Position; int probes = 0, lights = 0;
        for (int i = 0; i < RDP.Count; i++)
        {
            Vector3 c = RDP[i]; float dx = c.X - cp.X, dy = c.Y - cp.Y; float d2 = dx * dx + dy * dy;
            if (d2 > 190f * 190f) continue;
            float z = RDZ[i];
            if (float.IsNaN(z))
            {
                if (probes >= 6 || d2 > 130f * 130f) continue;
                probes++; float gz; if (!Gz(c.X, c.Y, RA.Z, out gz)) continue; RDZ[i] = gz; z = gz;
            }
            float h = RDH[i]; Vector3 al = RFwd(h) * 1.6f, rt = RRight(h) * 0.3f; Vector3 m = new Vector3(c.X, c.Y, z + 0.07f);
            bool red = ((i / 2) % 2) == 0;
            Quad(m - al - rt, m + al - rt, m + al + rt, m - al + rt, red ? 235 : 245, red ? 30 : 245, red ? 30 : 245);
            // أعمدة نيون مضيئة على جنبين الحلبة
            if ((i / 2) % 7 == 0)
            {
                int sd = (i % 2 == 0) ? -1 : 1; Vector3 pp = c + RRight(h) * (sd * 3.2f); bool cy = ((i / 14) % 2) == 0;
                int cr = cy ? 20 : 255, cg = cy ? 220 : 30, cb = cy ? 255 : 40;
                Function.Call(Hash.DRAW_MARKER, 1, pp.X, pp.Y, z + 3f, 0f, 0f, 0f, 0f, 0f, 0f, 0.28f, 0.28f, 6f, cr, cg, cb, 200, false, false, 2, false, 0, 0, false);
                if (lights < 8 && d2 < 110f * 110f) { lights++; Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, pp.X, pp.Y, z + 6.3f, cr, cg, cb, 26f, 7f); }
            }
        }
        // خط البداية/النهاية + بوابة
        Vector3 bs = RBase();
        float dxs = bs.X - cp.X, dys = bs.Y - cp.Y;
        if (dxs * dxs + dys * dys < 260f * 260f)
        {
            if (float.IsNaN(RStartZ)) { float gz; if (Gz(bs.X, bs.Y, RA.Z, out gz)) RStartZ = gz; }
            if (!float.IsNaN(RStartZ))
            {
                Vector3 fw = RFwd(RH), rt = RRight(RH); float z0 = RStartZ + 0.08f;
                for (int col = -5; col < 5; col++)
                    for (int row = 0; row < 2; row++)
                    {
                        Vector3 p0 = bs + rt * (col * 1.5f) + fw * (row * 1.2f); p0.Z = z0;
                        Vector3 a = p0, b = p0 + rt * 1.5f, cc = p0 + rt * 1.5f + fw * 1.2f, d = p0 + fw * 1.2f;
                        bool w = ((col + row) & 1) == 0;
                        Quad(a, b, cc, d, w ? 250 : 15, w ? 250 : 15, w ? 250 : 15);
                    }
                float px = RW + 1.3f;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Vector3 pp = bs + rt * (sd * px);
                    Function.Call(Hash.DRAW_MARKER, 1, pp.X, pp.Y, RStartZ + 3.6f, 0f, 0f, 0f, 0f, 0f, 0f, 0.7f, 0.7f, 7.2f, 230, 30, 30, 255, false, false, 2, false, 0, 0, false);
                    Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, pp.X, pp.Y, RStartZ + 7.5f, 255, 40, 40, 30f, 9f);
                }
                for (int cell = 0; cell < 14; cell++)
                    for (int rw = 0; rw < 3; rw++)
                    {
                        float l0 = -px + cell * (2f * px / 14f), l1 = l0 + 2f * px / 14f; float zb = RStartZ + 6f + rw * 0.8f;
                        Vector3 a = bs + rt * l0, b = bs + rt * l1; a.Z = zb; b.Z = zb; Vector3 cc = b; cc.Z = zb + 0.8f; Vector3 d = a; d.Z = zb + 0.8f;
                        bool w = ((cell + rw) & 1) == 0;
                        if (rw == 2) Quad(a, b, cc, d, w ? 235 : 255, w ? 30 : 200, w ? 30 : 30);
                        else Quad(a, b, cc, d, w ? 250 : 20, w ? 250 : 20, w ? 250 : 20);
                    }
                Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, bs.X, bs.Y, RStartZ + 8f, 255, 255, 255, 45f, 8f);
            }
        }
    }

    // ---------------- كاميرا + واجهة السباق ----------------
    Vector3 RPos(Rider r) { return Ok(r.V) ? r.V.Position : r.Pos; }
    void RLabels()
    {
        Vector3 cp = RCamOn ? RCamP : P.Position; int cnt = 0;
        List<Rider> vis = new List<Rider>(RRiders);
        vis.Sort(delegate(Rider a, Rider b) { return a.Pos.DistanceTo(cp).CompareTo(b.Pos.DistanceTo(cp)); });
        foreach (Rider r in vis)
        {
            Vector3 rp = RPos(r);
            float d = rp.DistanceTo(cp); if (d > 170f || cnt >= 14) continue;
            if (RFocus == r && RView == 2 && RS == 3) continue;
            float sx, sy; if (!Proj(rp + new Vector3(0f, 0f, 1.9f), out sx, out sy)) continue;
            cnt++;
            float hN = Math.Max(0.06f, Math.Min(0.15f, 0.2f * (14f / Math.Max(d, 8f))));
            string cf = CardOf(r.Id); bool drawn = false;
            if (cf != null) drawn = DrawCard(cf, sx, sy, hN);
            if (!drawn) { DrawFallback(sx, sy, r.Id, r.Name); }
            float sc = Math.Max(0.5f, Math.Min(1.15f, hN * 7.5f));
            float ty = sy - (drawn ? hN : 0.1f) - sc * 0.055f;
            Txt("TOP " + r.Rank, sx, ty, sc, 255, 225, 40);
        }
    }
    string RClock(double s) { int m = (int)s / 60; int ss = (int)s % 60; return m.ToString("00") + ":" + ss.ToString("00"); }

    // مخرج تلقائي: بيقص بين المتسابقين والزوايا
    void RDirector(double now)
    {
        if (RSorted.Count == 0) return;
        Rider f = R.NextDouble() < 0.5 ? RSorted[0] : RSorted[R.Next(Math.Min(RSorted.Count, 8))];
        RFocus = f; RFocusSet = true;
        int[] vs = { 1, 2, 2, 3, 4, 5, 6, 6 };
        RView = vs[R.Next(vs.Length)];
        RTsSet = false; RCamInit = false;
        RNextCut = now + Rf(4.5f, 8f);
    }
    // كاميرا ملاحقة المتسابق حسب المنظور: 1 ملاحقة، 2 عين السايق، 3 جانبية، 4 من قدام، 5 جوية، 6 من جنب الحلبة
    void RCamFollow(Rider f, int view, float dt, out float fov)
    {
        Vector3 p = RPos(f); float h = f.Hd; Vector3 fw = RFwd(h), rt = RRight(h);
        float sp = Math.Min(1.4f, f.Spd / 40f);
        float sh = 0.008f + 0.025f * sp + (f.Boosting ? 0.04f : 0f);
        Vector3 jit = new Vector3(Rf(-sh, sh), Rf(-sh, sh), Rf(-sh, sh));
        fov = 62f + sp * 14f + (f.Boosting ? 12f : 0f);
        float ka = 1f - (float)Math.Exp(-dt * 5.0);
        if (view == 1) RCamSet(p - fw * 6.8f + rt * (f.Lat * 0.1f) + new Vector3(0f, 0f, 2.3f) + jit, p + fw * 10f + new Vector3(0f, 0f, 1.0f), 1f);
        else if (view == 2)
        {
            Vector3 eye = p + fw * 0.30f + new Vector3(0f, 0f, 1.0f) + jit;
            Vector3 look = p + fw * 30f + rt * ((f.LatT - f.Lat) * 1.5f) + new Vector3(0f, 0f, 0.7f);
            RCamSet(eye, look, 1f);
            fov = 74f + sp * 18f + (f.Boosting ? 14f : 0f);
        }
        else if (view == 3) RCamSet(p + rt * 5.2f - fw * 1.5f + new Vector3(0f, 0f, 1.3f) + jit, p + new Vector3(0f, 0f, 0.9f) + fw * 1.5f, 1f);
        else if (view == 4) RCamSet(p + fw * 8.5f + rt * 1.2f + new Vector3(0f, 0f, 1.5f) + jit, p + new Vector3(0f, 0f, 1.1f), 1f);
        else if (view == 5) { RCamSet(p - fw * 24f + rt * 15f + new Vector3(0f, 0f, 16f), p + fw * 16f, ka); fov = 60f; }
        else
        {
            if (!RTsSet || f.S > RTsS + 25.0 || f.S < RTsS - 140.0)
            {
                RTsS = f.S + 75.0; Vector3 tp; float th; RPath(RTsS, out tp, out th);
                int sd = R.Next(2) == 0 ? -1 : 1;
                RTsP = tp + RRight(th) * (sd * (RW + 11f)); RTsP.Z = f.Rz + 2.4f; RTsSet = true;
            }
            RCamSet(RTsP, p + new Vector3(0f, 0f, 1.0f) + fw * 3f, 1f); fov = 34f;
        }
    }
    void RSpeedo(Rider f)
    {
        float kmh = f.Spd * 3.6f; float fr = Math.Min(1f, kmh / 260f);
        float cx = 0.865f, cy = 0.895f;
        Rect(cx, cy, 0.235f, 0.125f, 0, 0, 0, 150);
        Rect(cx, cy - 0.0625f, 0.235f, 0.004f, 255, 205, 40, 255);
        for (int i = 0; i < 22; i++)
        {
            bool on = (i + 1) / 22f <= fr + 0.001f;
            int rr = on ? Math.Min(255, 60 + i * 10) : 45, gg = on ? Math.Max(30, 230 - i * 10) : 45, bb = on ? 40 : 50;
            Rect(cx - 0.1f + i * 0.0095f, cy + 0.042f, 0.0072f, 0.012f + i * 0.0009f, rr, gg, bb, on ? 240 : 140);
        }
        Txt(((int)kmh).ToString(), cx - 0.04f, cy - 0.058f, 1.6f, 255, 255, 255);
        Txt("KM/H", cx + 0.06f, cy - 0.032f, 0.5f, 255, 225, 40);
        if (f.Boosting) Txt("TURBO", cx + 0.06f, cy - 0.012f, 0.5f, 255, 90, 40);
    }
    void RBoard()
    {
        int n = Math.Min(6, RSorted.Count);
        for (int i = 0; i < n; i++)
        {
            Rider r = RSorted[i]; float ny = 0.20f + i * 0.092f;
            int cr = i == 0 ? 255 : (i == 1 ? 205 : (i == 2 ? 205 : 255)), cg = i == 0 ? 215 : (i == 1 ? 205 : (i == 2 ? 127 : 255)), cb = i == 0 ? 0 : (i == 1 ? 215 : (i == 2 ? 50 : 255));
            Txt((i + 1).ToString(), 0.028f, ny - 0.062f, 0.95f, cr, cg, cb);
            string cf = CardOf(r.Id);
            if (!(cf != null && DrawCard(cf, 0.085f, ny, 0.078f))) DrawFallback(0.085f, ny, r.Id, r.Name);
            if (r.Fin) Txt("FIN", 0.128f, ny - 0.05f, 0.5f, 80, 255, 80);
        }
    }
    void RTick()
    {
        if (RS == 0) return;
        double now = Tn(); float dt = Math.Min(0.1f, Game.LastFrameTime); if (dt <= 0f) dt = 0.016f;
        Function.Call(Hash.SET_VEHICLE_DENSITY_MULTIPLIER_THIS_FRAME, 0f);
        Function.Call(Hash.SET_RANDOM_VEHICLE_DENSITY_MULTIPLIER_THIS_FRAME, 0f);
        Function.Call(Hash.SET_PARKED_VEHICLE_DENSITY_MULTIPLIER_THIS_FRAME, 0f);
        Function.Call(Hash.SET_PED_DENSITY_MULTIPLIER_THIS_FRAME, 0f);
        Function.Call(Hash.SET_SCENARIO_PED_DENSITY_MULTIPLIER_THIS_FRAME, 0f, 0f);
        Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
        Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
        Game.Player.WantedLevel = 0;
        if (RS == 5) { RScanTick(); return; }
        RDecorPump();
        if (RS == 1 && DateTime.Now >= RLobbyEnd) RGo();
        if (RS == 2)
        {
            int cdn = (int)Math.Ceiling((RCdEnd - DateTime.Now).TotalSeconds) - 1;
            if (cdn != RLastCd) { RLastCd = cdn; if (cdn >= 1 && cdn <= 3) RBeep(false); }
            if (DateTime.Now >= RCdEnd) { RS = 3; RGoShow = DateTime.Now.AddSeconds(1.2); RCamInit = false; RBeep(true); RNextCut = 0; RLastCd = -1; }
        }
        if (RS != 4) RMoveAll(dt, now); else RRank();
        if (RS == 3 && RSorted.Count > 0)
        {
            if (RAutoCam) { if (now >= RNextCut || RFocus == null || !Ok(RFocus.V)) RDirector(now); }
            else if (!RFocusSet) RFocus = RSorted[0];
        }
        if (Fr % 90 == 0) { try { Function.Call(Hash.REQUEST_WEAPON_ASSET, Hs("weapon_rpg"), 31, 0); } catch { } }
        // صوت المحركات
        if (Fr % 3 == 0)
        {
            float master = 0f, x = 0f;
            if (RS == 3 && RFocus != null)
            {
                x = Math.Min(1f, RFocus.Spd / 58f); int near = 0; foreach (Rider o in RRiders) if (RFocus.Pos.DistanceTo(o.Pos) < 40f) near++;
                master = Math.Min(1f, (RView == 2 ? 0.55f : 0.42f) + near * 0.02f) * (RFocus.Boosting ? 1f : 0.9f);
            }
            else if (RS == 2) { x = 0.6f + 0.15f * (float)Math.Sin(now * 12.0); master = 0.5f; }
            else if (RS == 1 && RRiders.Count > 0) { x = 0.12f; master = 0.25f; }
            else if (RS == 4) { x = 0f; master = 0.12f; }
            EngVol(master, x);
        }
        // الكاميرا
        if (RCamOn)
        {
            float k = 1f - (float)Math.Exp(-dt * 7.0); float fovT = 60f;
            if (RS == 4 && RFinSet)
            {
                double t = now - RFinT; Vector3 fw = RFwd(RFH), rt = RRight(RFH), b = RFBase; fovT = 52f;
                if (t < 3.2) RCamSet(b + fw * 5f + rt * 2.4f + new Vector3(0f, 0f, 0.9f), b + new Vector3(0f, 0f, 1.35f), 1f);
                else if (t < 7.2) RCamSet(b - fw * 2.6f + rt * 1.1f + new Vector3(0f, 0f, 1.9f), RFLine + new Vector3(0f, 0f, 0.4f), 1f);
                else RCamSet(b + fw * 11f + rt * 26f + new Vector3(0f, 0f, 7f), RFLine, k);
            }
            else if (RS == 4) { }
            else if (RS == 1 || RS == 2)
            {
                Vector3 ctr; float rad, hgt; double ang = now * 0.22;
                if (RFocusSet && RFocus != null && Ok(RFocus.V)) { ctr = RPos(RFocus) + new Vector3(0f, 0f, 1f); rad = 6.5f; hgt = 2.3f; }
                else
                {
                    Vector3 pc; float hc; RPath(-(6.0 + 3.5 * (RRiders.Count / 2)), out pc, out hc);
                    ctr = pc + new Vector3(0f, 0f, 1f); rad = Math.Min(42f, 17f + RRiders.Count * 0.7f); hgt = 6f + 3f * (float)Math.Sin(now * 0.3);
                }
                RCamSet(ctr + new Vector3((float)Math.Cos(ang) * rad, (float)Math.Sin(ang) * rad, hgt), ctr, k);
            }
            else if (RFocus != null && Ok(RFocus.V)) RCamFollow(RFocus, RView, dt, out fovT);
            else
            {
                Vector3 p; float h; RPath(-20.0, out p, out h);
                RCamSet(p - RFwd(h) * 18f + RRight(h) * 12f + new Vector3(0f, 0f, 12f), p + RFwd(h) * 14f, k);
            }
            RFov += (fovT - RFov) * Math.Min(1f, dt * 6f);
            Function.Call(Hash.SET_CAM_FOV, RCam, RFov);
        }
        RDrawTrack();
        RLabels();
        // واجهة
        if (RS == 1)
        {
            int rest = (int)Math.Max(0, (RLobbyEnd - DateTime.Now).TotalSeconds);
            Rect(0.5f, 0.062f, 0.34f, 0.115f, 0, 0, 0, 150);
            Rect(0.5f, 0.0045f, 0.34f, 0.004f, 255, 205, 40, 255);
            Txt("RACE STARTS IN", 0.5f, 0.008f, 0.6f, 255, 255, 255);
            Txt(RClock(rest), 0.5f, 0.036f, 1.3f, 255, 225, 40);
            Txt("RIDERS " + RRiders.Count + " / " + RMax + "     LAPS " + RLaps, 0.5f, 0.100f, 0.5f, 255, 255, 255);
            Txt("G = START    H = +1 MIN    C = AUTO CAM    T / Y = TEST RIDERS    F8 = FLIP SIDE", 0.5f, 0.965f, 0.4f, 255, 255, 255);
            int nj = Math.Min(10, RRiders.Count);
            for (int i = 0; i < nj; i++)
            {
                Rider r = RRiders[RRiders.Count - 1 - i]; float nx = 0.5f + (i - (nj - 1) / 2f) * 0.05f; string cf = CardOf(r.Id);
                if (!(cf != null && DrawCard(cf, nx, 0.945f, 0.075f))) DrawFallback(nx, 0.945f, r.Id, r.Name);
            }
        }
        else if (RS == 2)
        {
            int c = (int)Math.Ceiling((RCdEnd - DateTime.Now).TotalSeconds) - 1;
            Txt(c > 0 ? c.ToString() : "GET READY", 0.5f, 0.28f, c > 0 ? 4f : 1.6f, 255, 225, 40);
        }
        else if (RS == 3)
        {
            double ls = 0; foreach (Rider r in RRiders) if (r.S > ls) ls = r.S;
            int lap = (int)Math.Max(1, Math.Min(RLaps, Math.Floor(ls / RL) + 1));
            Rect(0.5f, 0.035f, 0.2f, 0.065f, 0, 0, 0, 140);
            Txt("LAP " + lap + " / " + RLaps, 0.5f, 0.008f, 1.1f, 255, 225, 40);
            RBoard();
            if (RFocus != null)
            {
                RSpeedo(RFocus);
                Txt("WATCHING  TOP " + RFocus.Rank + " / " + RRiders.Count, 0.5f, 0.885f, 0.5f, 255, 225, 40);
                Txt("VIEW: " + RViewName[RView] + " (V)    AUTO CAM " + (RAutoCam ? "ON" : "OFF") + " (C)    Q / E : change rider", 0.5f, 0.96f, 0.4f, 255, 255, 255);
            }
            if (DateTime.Now < RGoShow) Txt("GO!", 0.5f, 0.28f, 4f, 80, 255, 80);
        }
        else if (RS == 4 && RWin != null)
        {
            Txt("WINNER", 0.5f, 0.03f, 1.8f, 255, 225, 40);
            string cf = CardOf(RWin.Id);
            if (!(cf != null && DrawCard(cf, 0.5f, 0.42f, 0.3f))) DrawFallback(0.5f, 0.42f, RWin.Id, RWin.Name);
            Txt("TOP 1  -  " + RWin.Name, 0.5f, 0.44f, 0.9f, 255, 225, 40);
        }
    }
    void RKeys(KeyEventArgs e)
    {
        if (RS == 0) return;
        if (e.KeyCode == Keys.G) RGo();
        else if (e.KeyCode == Keys.H && RS == 1) { RLobbyEnd = RLobbyEnd.AddSeconds(60); Sub("~y~+1 minute"); }
        else if (e.KeyCode == Keys.V) { RView = RView % 6 + 1; RAutoCam = false; RTsSet = false; RCamInit = false; }
        else if (e.KeyCode == Keys.C) { RAutoCam = !RAutoCam; RNextCut = 0; Sub(RAutoCam ? "~g~Auto camera ON" : "~y~Auto camera OFF"); }
        else if (e.KeyCode == Keys.T) RTest(1);
        else if (e.KeyCode == Keys.Y) RTest(5);
        else if ((e.KeyCode == Keys.E || e.KeyCode == Keys.Q) && RS != 4 && RSorted.Count > 0)
        {
            int want = RFocus == null ? 1 : RFocus.Rank + (e.KeyCode == Keys.E ? -1 : 1);
            want = Math.Max(1, Math.Min(RSorted.Count, want));
            RFocus = RSorted[want - 1]; RFocusSet = true; RAutoCam = false; RCamInit = false; RTsSet = false;
        }
        else if (e.KeyCode == Keys.F8 && RS == 1) { RSide = -RSide; RSave(); RBuildDash(); Sub("~g~Track flipped to the other side"); }
    }


    void Rect(float x, float y, float w, float h, int r, int g, int b, int a) { Function.Call(Hash.DRAW_RECT, x, y, w, h, r, g, b, a); }
    // ---- تشيك بوينت القمة ----
    const float CpR = 3.5f; const int CpSecs = 20;
    DateTime CpIn = DateTime.MinValue; bool CpArmed = true;
    void DrawCp()
    {
        if (P.Position.DistanceTo(CpPos) > 1500f) return;
        Function.Call(Hash.DRAW_MARKER, 25, CpPos.X, CpPos.Y, CpPos.Z + 0.08f, 0f, 0f, 0f, 0f, 0f, 0f, CpR * 2f, CpR * 2f, 1f, 255, 20, 20, 210, false, false, 2, false, 0, 0, false);
    }
    void CpTick()
    {
        float dx = P.Position.X - CpPos.X, dy = P.Position.Y - CpPos.Y; double d = Math.Sqrt(dx * dx + dy * dy);
        bool inside = d < CpR && Math.Abs(P.Position.Z - CpPos.Z) < 6f;
        if (!MtOn) { CpIn = DateTime.MinValue; return; }
        if (!inside) { CpIn = DateTime.MinValue; if (d > CpR + 10f) CpArmed = true; return; }
        if (!CpArmed) return;
        if (CpIn == DateTime.MinValue) CpIn = DateTime.Now;
        int rest = CpSecs - (int)(DateTime.Now - CpIn).TotalSeconds;
        if (rest <= 0) { Wins++; CpIn = DateTime.MinValue; CpArmed = true; MtEnd = DateTime.Now.AddSeconds(MtBase); Sub("~g~You reached the top! WIN"); TP(Spawn); Function.Call(Hash.SET_NEW_WAYPOINT, CpPos.X, CpPos.Y); }
        else Txt("HOLD THE CIRCLE " + rest + "s", 0.5f, 0.22f, 0.9f, 255, 60, 60);
    }
    void Pull2(Entity e, float st)
    {
        Vector3 d = Bh - e.Position; float l = d.Length(); if (l < 1f) return;
        e.Velocity = d / l * Math.Min(120f, st + l * 0.2f);
    }
    void FlameAt(Vector3 r, float rz, float sc)
    {
        if (Fr % 2 != 0) return;
        Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core"); Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
        Function.Call(Hash.START_PARTICLE_FX_NON_LOOPED_AT_COORD, "veh_exhaust_afterburner", r.X, r.Y, r.Z, 0f, 0f, rz, sc * 1.6f, false, false, false);
    }
    void Plane(string[] list)
    {
        Vector3 pos = P.Position + P.ForwardVector * 6f + new Vector3(0, 0, 1.5f); float hd = P.Heading;
        Vehicle old = P.IsInVehicle() ? P.CurrentVehicle : null; Vehicle n = null;
        for (int i = 0; i < 8 && n == null; i++) n = Car(list[R.Next(list.Length)], pos, hd);
        if (n == null) { Sub("~r~Plane failed to load"); return; }
        if (old != null) { SmokeAtPos(old.Position, 4.6f); old.Delete(); }
        P.SetIntoVehicle(n, VehicleSeat.Driver); n.IsEngineRunning = true;
    }
    void Tri(Vector3 a, Vector3 b, Vector3 c, int r, int g, int bl) { Function.Call(Hash.DRAW_POLY, a.X, a.Y, a.Z, b.X, b.Y, b.Z, c.X, c.Y, c.Z, r, g, bl, 255); }
    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int r, int g, int bl) { Tri(a, b, c, r, g, bl); Tri(a, c, d, r, g, bl); Tri(c, b, a, r, g, bl); Tri(d, c, a, r, g, bl); }

    // ---------------- تأثيرات كل فريم ----------------
    // F6 = اختيار (1 جبل / 2 باركور) | F11 = بدء تحدي الجبل | F10 = حفظ نقطة الريسبن هون (القمة ثابتة)
    void Effects()
    {
        Fr++;
        CamTick();
        Ped p = P; Vehicle v = p.IsInVehicle() ? p.CurrentVehicle : null; DateTime now = DateTime.Now;
        List<string> done = null;
        foreach (KeyValuePair<string, DateTime> kv in Fx) if (now > kv.Value) { if (done == null) done = new List<string>(); done.Add(kv.Key); }
        if (done != null) foreach (string k in done) { Fx.Remove(k); End(k); }

        TurboTick(p, v);
        SoftTurbo(v);
        if (Fx.ContainsKey("lock")) Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 75, true);
        KeysFx(v); DrawFlags();
        if (Fx.ContainsKey("cage")) DrawCage();
        if (Fx.ContainsKey("cage") && p.Position.DistanceTo(CageC) > CageS - 0.3f)
        { Entity ce = v != null ? (Entity)v : (Entity)p; Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, ce.Handle, CageC.X, CageC.Y, CageC.Z, false, false, true); }
        if (Fx.ContainsKey("gas")) { Function.Call((Hash)0xE8A25867FBA3B05EUL, 0, 71, 1f); Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 72, true); }
        if (Fx.ContainsKey("jumpup")) Function.Call(Hash.SET_SUPER_JUMP_THIS_FRAME, Game.Player.Handle);
        if (Fx.ContainsKey("jumpdown")) Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 22, true);
        if (Fx.ContainsKey("speedup")) { Function.Call(Hash.SET_RUN_SPRINT_MULTIPLIER_FOR_PLAYER, Game.Player.Handle, 1.45f); Function.Call(Hash.SET_PED_MOVE_RATE_OVERRIDE, p.Handle, 1.3f); if (v != null) v.ForwardSpeed = Math.Min(v.Speed + 0.6f, 60f); }
        if (Fx.ContainsKey("slowdown")) { Function.Call(Hash.SET_PED_MOVE_RATE_OVERRIDE, p.Handle, 0.5f); if (v != null && v.Speed > 9f) v.ForwardSpeed = 9f; }
        if (Fx.ContainsKey("fire") && Fr % 40 == 0 && !p.IsOnFire) Function.Call(Hash.START_ENTITY_FIRE, p.Handle);
        if (Fx.ContainsKey("fart")) { Entity e = v != null ? (Entity)v : (Entity)p; e.Velocity = new Vector3(0, 0, 9f) + p.ForwardVector * 7f; }
        if (Fx.ContainsKey("rainbow") && Fr % 4 == 0)
        {
            Color col = Hsv((Fr * 3) % 360);
            foreach (Vehicle x in World.GetNearbyVehicles(p.Position, 80f)) { x.Mods.CustomPrimaryColor = col; x.Mods.CustomSecondaryColor = col; }
        }
        if (Fx.ContainsKey("quake"))
        {
            float qk = Math.Min(4f, 1f + 0.3f * (Pwr("quake") - 1));
            Entity me = v != null ? (Entity)v : (Entity)p;
            // الأرض نفسها بتهز اللاعب/السيارة (مش بس الشاشة)
            if (Fr % 2 == 0) me.Velocity = me.Velocity + new Vector3(Rf(-1f, 1f) * 2.4f * qk, Rf(-1f, 1f) * 2.4f * qk, (Fr % 4 == 0) ? Rf(0.8f, 2.4f) * qk : 0f);
            if (v == null && Fr % 24 == 0) Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, 700, 700, 0, false, false, false);
            if (Fr % 6 == 0)
            {
                foreach (Vehicle x in World.GetNearbyVehicles(p.Position, 70f)) if (x != v) x.Velocity = x.Velocity + new Vector3(Rf(-2, 2) * qk, Rf(-2, 2) * qk, Rf(0.5f, 3f) * qk);
            }
            if (Fr % 40 == 0)
            {
                int qn = 0;
                foreach (Ped x in World.GetNearbyPeds(p.Position, 60f)) { if (x == p || qn++ > 12) continue; Function.Call(Hash.SET_PED_TO_RAGDOLL, x.Handle, 900, 900, 0, false, false, false); }
            }
            if (Fr % 45 == 0) Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "ROAD_VIBRATION_SHAKE", 3f * qk);
        }
        if (Fx.ContainsKey("crazy") && v != null && Fr % 20 == 0) v.ForwardSpeed = Math.Max(v.Speed, 60f);
        if (Fx.ContainsKey("crazy") && Fr % 20 == 0)
            foreach (Vehicle x in World.GetNearbyVehicles(p.Position, 130f)) if (x != v && x.Driver != null) x.ForwardSpeed = 70f;
        if (Fx.ContainsKey("blackhole"))
        {
            for (int q = 0; q < 3; q++) { float sz = 30f - q * 7f; Function.Call(Hash.DRAW_MARKER, 28, Bh.X, Bh.Y, Bh.Z, 0f, 0f, 0f, 0f, 0f, 0f, sz, sz, sz, 0, 0, 0, 255, false, false, 2, false, 0, 0, false); }
            Function.Call(Hash.DRAW_MARKER, 25, Bh.X, Bh.Y, Bh.Z, 0f, 0f, 0f, 0f, 0f, 0f, 70f, 70f, 6f, 150, 60, 255, 150, false, false, 2, false, 0, 0, false);
            Function.Call(Hash.DRAW_MARKER, 25, Bh.X, Bh.Y, Bh.Z, 0f, 0f, 0f, 0f, 0f, 0f, 48f, 48f, 6f, 255, 120, 0, 170, false, false, 2, false, 0, 0, false);
            BhDraw();
            if (v == null) Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, 1000, 1000, 0, false, false, false);
            BhHold(v != null ? (Entity)v : (Entity)p);
            {
                int k = 0;
                foreach (Vehicle x in World.GetNearbyVehicles(p.Position, 700f)) { if (x == v) continue; if (k++ > 40) break; Pull2(x, 40f); if (x.Position.DistanceTo(Bh) < 18f) Function.Call(Hash.EXPLODE_VEHICLE, x.Handle, true, false); }
                k = 0;
                foreach (Ped x in World.GetNearbyPeds(p.Position, 700f)) { if (x == p) continue; if (k++ > 40) break; Function.Call(Hash.SET_PED_TO_RAGDOLL, x.Handle, 1500, 1500, 0, false, false, false); Pull2(x, 40f); if (x.Position.DistanceTo(Bh) < 18f) x.Kill(); }
            }
        }
        for (int ri = Riders.Count - 1; ri >= 0; ri--)
        {
            Ped rd = Riders[ri]; if (!Ok(rd) || rd.IsDead) { Riders.RemoveAt(ri); continue; }
            if (Fr % 110 == 0 && rd.Position.DistanceTo(p.Position) < 160f)
            {
                Vector3 s0 = rd.Position + new Vector3(0, 0, 1f), tg = p.Position + new Vector3(0, 0, 0.5f);
                Function.Call(Hash.SHOOT_SINGLE_BULLET_BETWEEN_COORDS, s0.X, s0.Y, s0.Z, tg.X, tg.Y, tg.Z, 150, true, Game.GenerateHash("weapon_rpg"), rd.Handle, true, true, 100f);
            }
        }
        // سلاح الفضائي بيدفّك (بدون ضرر)
        for (int ai = Aliens.Count - 1; ai >= 0; ai--)
        {
            Ped al = Aliens[ai];
            if (!Ok(al) || al.IsDead) { Aliens.RemoveAt(ai); continue; }
            if (Fr % 5 != 0) continue;
            float dd = al.Position.DistanceTo(p.Position);
            if (dd < 75f && Function.Call<bool>(Hash.IS_PED_SHOOTING, al.Handle)) AlienArc(al);
            if (false && now >= PushNext && Function.Call<bool>(Hash.IS_PED_SHOOTING, al.Handle))
            {
                float dx = p.Position.X - al.Position.X, dy = p.Position.Y - al.Position.Y;
                float ln = (float)Math.Sqrt(dx * dx + dy * dy); if (ln < 0.1f) continue;
                dx /= ln; dy /= ln; PushNext = now.AddMilliseconds(450);
                if (v != null) v.Velocity = v.Velocity + new Vector3(dx * 12f, dy * 12f, 2f);
                else { Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, 1500, 1500, 0, false, false, false); p.Velocity = new Vector3(dx * 13f, dy * 13f, 3f); }
            }
        }
        PlanetsTick(Game.LastFrameTime);
        AlienDraw();
        ZombiesTick(p, v, now);
        NewFxTick(p, v, now);
        if (Fx.ContainsKey("bounce") && v != null && Fr % 50 == 0 && v.HeightAboveGround < 1.6f) v.Velocity = v.Velocity + new Vector3(0f, 0f, 9f);
        if (Fx.ContainsKey("icegrip") && v != null) Function.Call((Hash)0x222FF6A823D122E2UL, v.Handle, true);
        if (RampsL.Count > 0)
        {
            for (int rpi = RampsL.Count - 1; rpi >= 0; rpi--) if (now > RampsL[rpi].Until) RampsL.RemoveAt(rpi);
            if (v != null && now >= RampLaunchNext && v.Speed > 7f)
            {
                foreach (RampI rp in RampsL)
                {
                    Vector3 rel = v.Position - rp.C; float al = Vector3.Dot(rel, rp.D);
                    float lat = Math.Abs(rel.X * rp.D.Y - rel.Y * rp.D.X);
                    if (lat < rp.Wid * 0.5f + 0.5f && al > rp.Len * 0.28f && al < rp.Len * 0.6f && v.HeightAboveGround < 3.5f)
                    { v.Velocity = v.Velocity + new Vector3(0f, 0f, 3.5f + 0.16f * v.Speed); RampLaunchNext = now.AddMilliseconds(1800); break; }
                }
            }
        }
        if (Fx.ContainsKey("nuke") && Fr % Math.Max(2, 8 / Pwr("nuke")) == 0)
        {
            double an = R.NextDouble() * 6.283; float rd = Rf(30f, 150f);
            Boom(p.Position + new Vector3((float)Math.Cos(an) * rd, (float)Math.Sin(an) * rd, 0f), R.Next(2) == 0 ? 4 : 6, 3f);
        }
        for (int i = Meteors.Count - 1; i >= 0; i--)
        {
            Prop m = Meteors[i];
            if (!Ok(m)) { Meteors.RemoveAt(i); continue; }
            m.Velocity = new Vector3(0, 0, -65f);
            if (m.HeightAboveGround < 3f) { Boom(m.Position, 4, 2f); m.Delete(); Meteors.RemoveAt(i); }
        }
        if (SlapLeft > 0 && DateTime.Now >= SlapNext) { DoSlap(); SlapLeft--; SlapNext = DateTime.Now.AddSeconds(1.6); }
        for (int i = Slaps.Count - 1; i >= 0; i--)
        {
            Ped s = Slaps[i];
            if (!Ok(s) || s.IsDead) { Slaps.RemoveAt(i); continue; }
            if (s.Position.DistanceTo(p.Position) < 2.4f)
            {
                Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, 2500, 2500, 0, false, false, false);
                p.Velocity = s.ForwardVector * 9f + new Vector3(0, 0, 4f);
                p.Health = Math.Max(p.Health - 15, Math.Min(p.Health, 101));
                Function.Call(Hash.TASK_SMART_FLEE_PED, s.Handle, p.Handle, 80f, -1, false, false);
                Slaps.RemoveAt(i);
            }
        }
    }

    void Txt(string s, float x, float y, float sc, int r, int g, int b)
    {
        Function.Call(Hash.SET_TEXT_FONT, 4);
        Function.Call(Hash.SET_TEXT_SCALE, 0f, sc);
        Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, 255);
        Function.Call(Hash.SET_TEXT_OUTLINE);
        Function.Call(Hash.SET_TEXT_CENTRE, true);
        Function.Call((Hash)0x25FBB336DF1804CBUL, "STRING");
        Function.Call((Hash)0x6C188BE134E074AAUL, s);
        Function.Call((Hash)0xCD015E5BB0D96A57UL, x, y, 0);
    }

    // كادر المرسل (صورة + اسم) فوق السيارة/الشخص
    void Labels()
    {
        Vector3 pp = P.Position;
        for (int i = Lbls.Count - 1; i >= 0; i--)
        {
            Lbl l = Lbls[i];
            if (!Ok(l.E) || DateTime.Now > l.Until || l.E.IsDead) { Lbls.RemoveAt(i); continue; }
            l.D = l.E.Position.DistanceTo(pp);
        }
        List<Lbl> vis = new List<Lbl>();
        foreach (Lbl l in Lbls) if (l.D <= 160f && (l.Name != "" || l.Id != "")) vis.Add(l);
        if (vis.Count == 0) return;
        vis.Sort(delegate(Lbl x1, Lbl x2) { return x1.D.CompareTo(x2.D); });
        int cnt = 0;
        foreach (Lbl l in vis)
        {
            if (cnt >= 8) break;
            Vector3 top = l.E.Position + new Vector3(0, 0, l.H);
            OutputArgument ox = new OutputArgument(), oy = new OutputArgument();
            if (!Function.Call<bool>((Hash)0x34E82F05DF2974F5UL, top.X, top.Y, top.Z, ox, oy)) continue;
            cnt++;
            float sx = ox.GetResult<float>(), sy = oy.GetResult<float>();
            float hN = Math.Max(0.065f, Math.Min(0.17f, 0.2f * (14f / Math.Max(l.D, 8f))));
            string cf = CardOf(l.Id);
            if (cf != null && DrawCard(cf, sx, sy, hN)) continue;
            if (!SprOk && SprInit && !SprWarned) { SprWarned = true; Sub("~y~Update ScriptHookVDotNet for HD profile pictures"); }
            DrawFallback(sx, sy, l.Id, l.Name);
        }
    }

    void Pump()
    {
        DateTime now = DateTime.Now;
        List<Sch> due = null;
        for (int i = 0; i < Sched.Count; i++) if (Sched[i].At <= now) { if (due == null) due = new List<Sch>(); due.Add(Sched[i]); }
        if (due != null) foreach (Sch s in due) { Sched.Remove(s); try { s.Do(); } catch { } }
        FxTick();
        for (int i = Puffs.Count - 1; i >= 0; i--)
        {
            Puff pf = Puffs[i];
            if (pf.At > now) continue;
            Puffs.RemoveAt(i);
            Vector3 pos = pf.P;
            if (pf.E != null) { if (!Ok(pf.E)) continue; pos = pf.E.Position + pf.P; }
            RedPuff(pos, pf.Sc);
        }
        string[] olds = null;
        lock (CL) { if (OldCards.Count > 0) { olds = OldCards.ToArray(); OldCards.Clear(); } }
        if (olds != null) foreach (string f in olds) { SprCache.Remove(f); try { File.Delete(f); } catch { } }
    }


    // =====================================================================
    //  LOOK: ألوان السيارات بلون العلم + جاكيت ASMARO + ستايل الجو
    // =====================================================================
    readonly Dictionary<string, Color[]> FlagPal = new Dictionary<string, Color[]>();

    // بياخد أهم 3 ألوان من صورة العلم (الألوان الزاهية الها أفضلية)
    static Color[] FlagPalette(Bitmap src)
    {
        int W = 48, H = 32;
        long[] sr = new long[512], sg = new long[512], sb = new long[512]; int[] n = new int[512];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = src.GetPixel(Math.Min(src.Width - 1, x * src.Width / W), Math.Min(src.Height - 1, y * src.Height / H));
                if (c.A < 128) continue;
                int k = ((c.R >> 5) << 6) | ((c.G >> 5) << 3) | (c.B >> 5);
                sr[k] += c.R; sg[k] += c.G; sb[k] += c.B; n[k]++;
            }
        List<Color> cols = new List<Color>(); List<double> sc = new List<double>();
        for (int k = 0; k < 512; k++)
        {
            if (n[k] < 6) continue;
            Color c = Color.FromArgb(255, (int)(sr[k] / n[k]), (int)(sg[k] / n[k]), (int)(sb[k] / n[k]));
            int mx = Math.Max(c.R, Math.Max(c.G, c.B)), mn = Math.Min(c.R, Math.Min(c.G, c.B));
            double sat = mx == 0 ? 0 : (double)(mx - mn) / mx;
            cols.Add(c); sc.Add(n[k] * (1.0 + 1.3 * sat));
        }
        Color[] res = new Color[3];
        if (cols.Count == 0) { res[0] = Color.FromArgb(225, 20, 35); res[1] = Color.White; res[2] = res[0]; return res; }
        int b0 = 0; for (int i = 1; i < cols.Count; i++) if (sc[i] > sc[b0]) b0 = i;
        res[0] = cols[b0];
        int b1 = -1; for (int i = 0; i < cols.Count; i++) { if (CDist(cols[i], res[0]) < 110) continue; if (b1 < 0 || sc[i] > sc[b1]) b1 = i; }
        res[1] = b1 >= 0 ? cols[b1] : Color.FromArgb(255, res[0].R * 6 / 10, res[0].G * 6 / 10, res[0].B * 6 / 10);
        int b2 = -1; for (int i = 0; i < cols.Count; i++) { if (CDist(cols[i], res[0]) < 90 || CDist(cols[i], res[1]) < 90) continue; if (b2 < 0 || sc[i] > sc[b2]) b2 = i; }
        res[2] = b2 >= 0 ? cols[b2] : res[0];
        return res;
    }
    static double CDist(Color a, Color b) { double dr = a.R - b.R, dg = a.G - b.G, db = a.B - b.B; return Math.Sqrt(dr * dr + dg * dg + db * db); }

    void PaintFlagCar(FlagCar f)
    {
        Color[] pal = null;
        lock (FGL) { if (!FlagPal.TryGetValue(f.Cc, out pal)) pal = null; }
        if (!Ok(f.V)) return;
        if (pal == null && (DateTime.Now - f.Born).TotalSeconds < 8) return;
        f.Painted = true;
        Vehicle v = f.V; int h = v.Handle;
        Tune(v);
        if (pal == null) return;
        v.Mods.CustomPrimaryColor = pal[0];
        v.Mods.CustomSecondaryColor = pal[1];
        Function.Call(Hash.SET_VEHICLE_TYRE_SMOKE_COLOR, h, pal[2].R, pal[2].G, pal[2].B);
        for (int i = 0; i < 4; i++) Function.Call((Hash)0x2AA720E4287BF269UL, h, i, true);
        Function.Call((Hash)0x8E0A582209A62695UL, h, pal[2].R, pal[2].G, pal[2].B);
        v.DirtLevel = 0f;
    }

    // ---------------- صباح ثابت (ضو صبح دايم، سما صافية، ألوان أهدى) ----------------
    int WxMode = 1, Lang = 1, LastWebHp = -1; bool FastOn;
    static readonly string[] WxEn = { "OFF", "BRIGHT", "SHARP", "WARM", "CLEAN" };
    static readonly string[] WxAr = { "مطفي", "زاهي", "حاد", "دافي", "نضيف" };
    DateTime WxNext = DateTime.MinValue, WxFull = DateTime.MinValue;

    void LoadLook()
    {
        try
        {
            string f = Path.Combine(Dir, "look2.txt");
            if (!File.Exists(f)) return;
            string[] s = File.ReadAllText(f).Split(',');
            int a, b, c;
            int gh; if (s.Length >= 5 && int.TryParse(s[4], out gh) && gh > 0) GiftHp = gh;
            int lg; if (s.Length >= 4 && int.TryParse(s[3], out lg)) Lang = lg != 0 ? 1 : 0;
            if (s.Length >= 3 && int.TryParse(s[0], out a) && int.TryParse(s[1], out b) && int.TryParse(s[2], out c)) { WxMode = Math.Max(0, Math.Min(4, a)); Hp = Math.Max(0, Math.Min(HpMax, b)); FastOn = c != 0; }
        }
        catch { }
    }
    void SaveLook() { try { File.WriteAllText(Path.Combine(Dir, "look2.txt"), WxMode + "," + Hp + "," + (FastOn ? 1 : 0) + "," + Lang + "," + GiftHp); } catch { } }

    bool FxOn(string n) { DateTime e; return Fx.TryGetValue(n, out e) && e > DateTime.Now; }

    void MorningTick()
    {
        if (WxMode == 0) return;
        // مسافة تفاصيل أبعد (مباني / شجر / أرض)
        Function.Call((Hash)0xA76359FC80B2438EUL, 1.5f);
        DateTime now = DateTime.Now;
        if (now < WxNext || FxOn("wxgift")) return;
        WxNext = now.AddSeconds(1);
        Function.Call(Hash.SET_CLOCK_TIME, WxMode == 3 ? 8 : 10, WxMode == 3 ? 15 : 30, 0);
        Function.Call(Hash.PAUSE_CLOCK, true);
        if (now >= WxFull)
        {
            WxFull = now.AddSeconds(15);
            Function.Call(Hash.SET_WEATHER_TYPE_NOW_PERSIST, "CLEAR");
            Function.Call((Hash)0x643E26EA6E024D92UL, 0f); // بلا مطر وبلا أرض مبلولة
        }
        if (!FxOn("drunk"))
        {
            if (WxMode == 4) Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
            else
            {
                Function.Call(Hash.SET_TIMECYCLE_MODIFIER, WxMode == 2 ? "rply_contrast" : "rply_saturation");
                Function.Call(Hash.SET_TIMECYCLE_MODIFIER_STRENGTH, WxMode == 1 ? 0.18f : (WxMode == 2 ? 0.5f : 0.12f));
            }
        }
        if (P.IsInVehicle()) P.CurrentVehicle.DirtLevel = 0f; // تلميع السيارة لتبين الانعكاسات
    }
    void MorningOff()
    {
        Function.Call((Hash)0x643E26EA6E024D92UL, -1f);
        Function.Call(Hash.PAUSE_CLOCK, false);
        Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
        Function.Call((Hash)0xCCC39339BEF76CF5UL);
    }
    void MountainLook() { WxNext = DateTime.MinValue; WxFull = DateTime.MinValue; }

    // ---------------- الشخصيات الثلاثة + الملابس ----------------
    static readonly string[] CharModels = { "player_zero", "player_one", "player_two" };
    static readonly string[] CharNames = { "MICHAEL", "FRANKLIN", "TREVOR" };
    int CharIdx()
    {
        int h = P.Model.Hash;
        for (int i = 0; i < 3; i++) if (Hs(CharModels[i]) == h) return i;
        return -1;
    }
    void SwitchChar(int i)
    {
        if (P.IsDead) return;
        Model md = new Model(CharModels[i]);
        if (!md.IsValid || !md.Request(3000)) { Sub("~r~Character not loaded, try again"); return; }
        Ped p = P;
        Vehicle v = p.IsInVehicle() ? p.CurrentVehicle : null;
        List<string> had = new List<string>();
        foreach (string w in Guns) if (Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, p.Handle, Hs(w), false)) had.Add(w);
        Game.Player.ChangeModel(md);
        md.MarkAsNoLongerNeeded();
        p = P;
        Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, p.Handle);
        foreach (string w in had) Function.Call(Hash.GIVE_WEAPON_TO_PED, p.Handle, Hs(w), 500, false, false);
        if (v != null && v.Exists()) p.SetIntoVehicle(v, VehicleSeat.Driver);
        if (Hp > 0) { p.MaxHealth = Hp + 100; p.Health = p.MaxHealth; }
        HudLast = -1;
        SmokeAtPos(p.Position, 2.2f);
        Sub("~g~" + CharNames[i]);
    }
    void RandomClothes()
    {
        Ped p = P;
        // الراس والشعر بيضلوا متل ما هني
        int[] keep = { 0, 1, 2 };
        int[] d = new int[3], t = new int[3];
        for (int i = 0; i < 3; i++) { d[i] = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, p.Handle, keep[i]); t[i] = Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, p.Handle, keep[i]); }
        Function.Call(Hash.SET_PED_RANDOM_COMPONENT_VARIATION, p.Handle, 0);
        for (int i = 0; i < 3; i++) Function.Call(Hash.SET_PED_COMPONENT_VARIATION, p.Handle, keep[i], d[i], t[i], 0);
        Sub("~g~New outfit");
    }

    // ---------------- الدم (HP) + شريط أسفل الشاشة ----------------
    const int HpMax = 100000;
    int HudLast = -1; float HudTrail; DateTime HurtUntil = DateTime.MinValue, HpCheck = DateTime.MinValue;
    int HpShown() { return Hp > 0 ? Hp : Math.Max(100, P.MaxHealth - 100); }
    void SetHp(int h)
    {
        Hp = Math.Max(100, Math.Min(HpMax, h));
        Ped p = P; p.MaxHealth = Hp + 100; if (!p.IsDead) p.Health = p.MaxHealth;
        HudLast = -1; SaveLook(); Sub("~r~HP " + Hp);
    }
    void HpHud()
    {
        Ped p = P; DateTime now = DateTime.Now;
        if (Hp > 0 && now > HpCheck && !p.IsDead)
        {
            HpCheck = now.AddSeconds(1);
            if (p.MaxHealth != Hp + 100) { int keep = p.Health; p.MaxHealth = Hp + 100; p.Health = Math.Min(keep, p.MaxHealth); }
        }
        if (RS != 0) return;
        int max = Math.Max(1, p.MaxHealth - 100);
        int hp = p.IsDead ? 0 : Math.Max(0, Math.Min(max, p.Health - 100));
        if (HudLast < 0) HudTrail = hp;
        else if (hp < HudLast) HurtUntil = now.AddMilliseconds(900);
        HudLast = hp;
        if (HudTrail > hp) HudTrail = Math.Max(hp, HudTrail - max * 0.35f * Game.LastFrameTime); else HudTrail = hp;
        bool hurt = now < HurtUntil, low = hp * 4 < max;
        float w = 0.34f, h = 0.028f, cx = 0.5f, cy = 0.944f, left = cx - w / 2f;
        if (hurt || low)
        {
            int a = (int)(60 + 90 * Math.Abs(Math.Sin(now.TimeOfDay.TotalMilliseconds / 110.0)));
            Rect(cx, cy, w + 0.012f, h + 0.020f, 255, 20, 20, a / 2);
            Rect(cx, cy, w + 0.006f, h + 0.010f, 255, 40, 40, a);
        }
        Rect(cx, cy, w + 0.003f, h + 0.005f, 0, 0, 0, 200);
        float tr = w * Math.Min(1f, HudTrail / max), fr = w * ((float)hp / max);
        Rect(left + tr / 2f, cy, tr, h, 255, 190, 170, 200);
        Rect(left + fr / 2f, cy, fr, h, 215, 25, 30, 255);
        Rect(left + fr / 2f, cy - h * 0.28f, fr, h * 0.3f, 255, 95, 90, 180);
        Txt("HP  " + hp + " / " + max, cx, cy - 0.066f, 0.55f, 255, hurt ? 90 : 225, hurt ? 90 : 225);
    }

    // ---------------- سرعة + نطة (F5) ----------------
    void ToggleFast()
    {
        FastOn = !FastOn; SaveLook();
        if (!FastOn) { Function.Call(Hash.SET_RUN_SPRINT_MULTIPLIER_FOR_PLAYER, Game.Player.Handle, 1f); Function.Call(Hash.SET_PED_MOVE_RATE_OVERRIDE, P.Handle, 1f); }
        Sub(FastOn ? "~g~SPEED + JUMP: ON" : "~y~SPEED + JUMP: OFF");
    }
    void FastTick()
    {
        if (!FastOn || FxOn("slowdown") || RS != 0) return;
        Ped p = P;
        if (p.IsInVehicle()) return;
        Function.Call(Hash.SET_RUN_SPRINT_MULTIPLIER_FOR_PLAYER, Game.Player.Handle, 1.35f);
        Function.Call(Hash.SET_PED_MOVE_RATE_OVERRIDE, p.Handle, 1.15f);
        if (!FxOn("jumpdown")) Function.Call(Hash.SET_SUPER_JUMP_THIS_FRAME, Game.Player.Handle);
    }

    // ---------------- أسهم الطريق للجبل ----------------
    readonly List<Vector3> Route = new List<Vector3>();
    DateTime RouteNext = DateTime.MinValue, WpNext = DateTime.MinValue;
    float GroundAt(Vector3 q, float above, float tol)
    {
        OutputArgument z = new OutputArgument();
        if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, q.X, q.Y, q.Z + above, z, false))
        {
            float g = z.GetResult<float>();
            if (g != 0f && Math.Abs(g - q.Z) < tol) return g;
        }
        return q.Z;
    }
    readonly List<Vector3[]> Arrows = new List<Vector3[]>();
    static readonly float[,] ArrowShape = { { 1.1f, 0f }, { -0.55f, 0.9f }, { -0.55f, -0.9f }, { -1.1f, 0.9f }, { -1.1f, -0.9f }, { 0.4f, 0f } };
    void BuildRoute(Vector3 pp)
    {
        Route.Clear();
        for (int i = 1; i <= 16; i++)
        {
            OutputArgument o = new OutputArgument();
            if (!Function.Call<bool>((Hash)0xF3162836C28F9DA5UL, o, true, i * 7f, 0)) break;
            Vector3 q = o.GetResult<Vector3>();
            if (q.DistanceTo(pp) > 200f) break;
            q.Z = GroundAt(q, 4f, 8f); Route.Add(q);
        }
        if (Route.Count < 2)
        {
            // ما في طريق GPS (برا الشارع): أسهم مباشرة صوب القمة
            Route.Clear();
            Vector3 d = CpPos - pp; d.Z = 0f;
            float len = d.Length();
            if (len >= 8f)
            {
                d = d / len;
                float z = pp.Z - 0.9f;
                for (int i = 1; i <= 9 && i * 6f < len; i++)
                {
                    Vector3 q = new Vector3(pp.X + d.X * i * 6f, pp.Y + d.Y * i * 6f, z);
                    q.Z = GroundAt(q, 25f, 30f); z = q.Z; Route.Add(q);
                }
            }
        }
        // كل راس من السهم بياخد ارتفاع الأرض تحته: ما بيغرق بالطلعة
        Arrows.Clear();
        for (int i = 0; i < Route.Count; i++)
        {
            Vector3 a = Route[i];
            Vector3 d = i + 1 < Route.Count ? Route[i + 1] - a : (i > 0 ? a - Route[i - 1] : CpPos - a);
            float len = (float)Math.Sqrt(d.X * d.X + d.Y * d.Y); if (len < 0.1f) continue;
            float slope = d.Z / len;
            d = new Vector3(d.X / len, d.Y / len, 0f);
            Vector3 side = new Vector3(-d.Y, d.X, 0f);
            Vector3[] pts = new Vector3[6];
            for (int k = 0; k < 6; k++)
            {
                float fw = ArrowShape[k, 0];
                Vector3 q = a + d * fw + side * ArrowShape[k, 1];
                q.Z = a.Z + slope * fw;
                q.Z = GroundAt(q, 2.5f, 3f) + 0.38f;
                pts[k] = q;
            }
            Arrows.Add(pts);
        }
    }
    void Poly(Vector3 a, Vector3 b, Vector3 c, int r, int g, int bl, int al)
    {
        Function.Call(Hash.DRAW_POLY, a.X, a.Y, a.Z, b.X, b.Y, b.Z, c.X, c.Y, c.Z, r, g, bl, al);
        Function.Call(Hash.DRAW_POLY, c.X, c.Y, c.Z, b.X, b.Y, b.Z, a.X, a.Y, a.Z, r, g, bl, al);
    }
    void RouteTick()
    {
        if (!MtOn || !MtGps || RS != 0 || PkOn || PolOn) return;
        Vector3 pp = P.Position;
        float dist = D2(pp, CpPos);
        if (dist < 15f) return;
        DateTime now = DateTime.Now;
        if (now > WpNext) { WpNext = now.AddSeconds(5); if (dist > 80f && !Function.Call<bool>(Hash.IS_WAYPOINT_ACTIVE)) Function.Call(Hash.SET_NEW_WAYPOINT, CpPos.X, CpPos.Y); }
        if (now > RouteNext) { RouteNext = now.AddMilliseconds(350); BuildRoute(pp); }
        // اللون بيتحول من أحمر لأخضر كل ما تقرّب
        float near = 1f - Math.Min(1f, dist / 3000f);
        int cr = (int)(255 - 215 * near), cg = (int)(40 + 215 * near);
        double t = now.TimeOfDay.TotalSeconds;
        for (int i = 0; i < Arrows.Count; i++)
        {
            Vector3[] q = Arrows[i];
            int al = 120 + (int)(130 * Math.Max(0, Math.Sin(t * 6.0 - i * 0.8)));
            Poly(q[0], q[1], q[3], cr, cg, 30, al); Poly(q[0], q[3], q[5], cr, cg, 30, al);
            Poly(q[0], q[4], q[2], cr, cg, 30, al); Poly(q[0], q[5], q[4], cr, cg, 30, al);
        }
        Txt("MOUNTAIN  " + (dist >= 1000f ? (dist / 1000f).ToString("0.0") + " km" : ((int)dist) + " m"), 0.5f, 0.830f, 0.42f, cr, cg, 60);
    }

    // ---------------- تيربو سلس + نار من الإشكمون + شرار من الدواليب ----------------
    float BoostAmt;
    void TurboTick(Ped p, Vehicle v)
    {
        float target = 0f;
        if (Fx.ContainsKey("boost")) target = Math.Max(target, LvlM("boost"));
        if (Fx.ContainsKey("boost2")) target = Math.Max(target, 1.5f * LvlM("boost2"));
        float dt = Math.Min(0.05f, Game.LastFrameTime);
        // صعود سريع ونزول ناعم: ما في قطع مفاجئ
        if (target > BoostAmt) BoostAmt = Math.Min(target, BoostAmt + 6f * dt);
        else BoostAmt = Math.Max(target, BoostAmt - 1.2f * dt);
        bool nitro = BoostAmt > 0.1f || (v != null && Fx.ContainsKey("speedup"));
        if (v == null)
        {
            if (nitro) FlameAt(p.GetOffsetPosition(new Vector3(0f, -0.5f, 0f)), p.Rotation.Z, 0.8f);
            return;
        }
        if (!nitro) return;
        bool air = Function.Call<bool>(Hash.IS_ENTITY_IN_AIR, v.Handle);
        if (BoostAmt > 0.1f && !air)
        {
            Vector3 f = v.ForwardVector, vel = v.Velocity;
            float cur = vel.X * f.X + vel.Y * f.Y + vel.Z * f.Z;
            float cap = Math.Min(48f + 14f * BoostAmt, 105f);
            if (cur > -2f && cur < cap) v.Velocity = vel + f * Math.Min(cap - cur, 24f * Math.Min(BoostAmt, 3f) * dt);
        }
        NitroFx(v, air);
    }
    void NitroFx(Vehicle v, bool air)
    {
        if (Fr % 2 != 0) return;
        Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
        Vector3 rot = v.Rotation;
        List<Vector3> ex = new List<Vector3>();
        foreach (string bn in new string[] { "exhaust", "exhaust_2", "exhaust_3", "exhaust_4" })
        {
            int bi = Function.Call<int>(Hash.GET_ENTITY_BONE_INDEX_BY_NAME, v.Handle, bn);
            if (bi != -1) ex.Add(Function.Call<Vector3>(Hash.GET_WORLD_POSITION_OF_ENTITY_BONE, v.Handle, bi));
        }
        if (ex.Count == 0) { ex.Add(v.GetOffsetPosition(new Vector3(-0.5f, -2.3f, -0.3f))); ex.Add(v.GetOffsetPosition(new Vector3(0.5f, -2.3f, -0.3f))); }
        foreach (Vector3 q in ex)
        {
            Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
            Function.Call(Hash.START_PARTICLE_FX_NON_LOOPED_AT_COORD, "veh_backfire", q.X, q.Y, q.Z, rot.X, rot.Y, rot.Z, 1.5f, false, false, false);
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, q.X, q.Y, q.Z, 255, 120, 20, 3.5f, 4f);
        }
        if (air || v.Speed < 5f) return;
        Vector3 back = v.ForwardVector * -1f, rv = v.RightVector;
        foreach (string bn in new string[] { "wheel_lr", "wheel_rr", "wheel_r" })
        {
            int bi = Function.Call<int>(Hash.GET_ENTITY_BONE_INDEX_BY_NAME, v.Handle, bn);
            if (bi == -1) continue;
            Vector3 q = Function.Call<Vector3>(Hash.GET_WORLD_POSITION_OF_ENTITY_BONE, v.Handle, bi);
            q.Z -= 0.32f;
            if (Fr % 6 == 0)
            {
                Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
                Function.Call(Hash.START_PARTICLE_FX_NON_LOOPED_AT_COORD, "ent_brk_sparking_wires", q.X, q.Y, q.Z, 0f, 0f, rot.Z, 0.8f, false, false, false);
            }
            for (int i = 0; i < 7; i++)
            {
                Vector3 a = q + back * Rf(0f, 0.6f) + rv * Rf(-0.15f, 0.15f) + new Vector3(0f, 0f, Rf(0f, 0.2f));
                Vector3 b = a + back * Rf(0.15f, 0.9f) + new Vector3(0f, 0f, Rf(-0.03f, 0.22f));
                Function.Call(Hash.DRAW_LINE, a.X, a.Y, a.Z, b.X, b.Y, b.Z, 255, R.Next(120, 240), 40, 255);
            }
        }
    }

    // ---------------- دخان ملون ----------------
    class Puffer { public int H; public Entity E; public DateTime Until; }
    readonly List<Puffer> Plumes = new List<Puffer>();
    static readonly Color[] SmokeColors = { Color.FromArgb(255, 30, 40), Color.FromArgb(40, 120, 255), Color.FromArgb(40, 255, 90), Color.FromArgb(200, 50, 255), Color.FromArgb(255, 150, 0), Color.FromArgb(0, 235, 255), Color.FromArgb(255, 60, 170), Color.FromArgb(255, 230, 20) };
    int SmokeIdx;
    Color RandColor() { SmokeIdx = (SmokeIdx + 1 + R.Next(SmokeColors.Length - 1)) % SmokeColors.Length; return SmokeColors[SmokeIdx]; }
    void Plume(Entity e, Vector3 off, string fx, float sc, Color col, double secs)
    {
        if (e == null || Plumes.Count >= 36) return;
        Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
        Function.Call((Hash)0x6C38AF3693A69A91UL, "core");
        int h = Function.Call<int>(Hash.START_PARTICLE_FX_LOOPED_ON_ENTITY, fx, e.Handle, off.X, off.Y, off.Z, 0f, 0f, 0f, sc, false, false, false);
        if (h == 0) return;
        Function.Call(Hash.SET_PARTICLE_FX_LOOPED_COLOUR, h, col.R / 255f, col.G / 255f, col.B / 255f, false);
        Puffer q = new Puffer(); q.H = h; q.E = e; q.Until = DateTime.Now.AddSeconds(secs); Plumes.Add(q);
    }
    void PlumeTick()
    {
        for (int i = Plumes.Count - 1; i >= 0; i--)
        {
            Puffer q = Plumes[i];
            if (DateTime.Now < q.Until && Ok(q.E)) continue;
            Function.Call(Hash.STOP_PARTICLE_FX_LOOPED, q.H, false);
            Plumes.RemoveAt(i);
        }
    }
    void PlumeClear() { foreach (Puffer q in Plumes) Function.Call(Hash.STOP_PARTICLE_FX_LOOPED, q.H, false); Plumes.Clear(); }

    // سيارة جديدة: دخان ملون من كل الجهات + نار من ورا
    Vehicle ShowCar; DateTime ShowUntil = DateTime.MinValue;
    void CarShow(Vehicle v)
    {
        Color col = RandColor();
        Plume(v, new Vector3(0f, 1.6f, 0.2f), "exp_grd_grenade_smoke", 1.1f, col, 3.5);
        Plume(v, new Vector3(-0.9f, 0f, -0.3f), "exp_grd_flare", 2.0f, col, 3.5);
        Plume(v, new Vector3(0.9f, 0f, -0.3f), "exp_grd_flare", 2.0f, col, 3.5);
        Plume(v, new Vector3(0f, -2.3f, -0.1f), "exp_grd_grenade_smoke", 1.3f, col, 3.5);
        ShowCar = v; ShowUntil = DateTime.Now.AddSeconds(2.5);
    }

    // ---------------- "دم كامل" = زيادة دم ----------------
    int GiftHp = 100, FireFr;
    static readonly int[] GiftHpOpts = { 10, 20, 40, 50, 60, 80, 100, 120, 150, 200, 250, 300, 400, 500, 750, 1000, 1500, 2000, 5000 };
    void AddHp(int amt)
    {
        Ped p = P; if (p.IsDead) return;
        int max = Math.Max(1, p.MaxHealth - 100);
        int now = Math.Max(0, p.Health - 100);
        int total = Math.Min(HpMax, now + amt);
        if (total > max) { Hp = total; p.MaxHealth = Hp + 100; }
        p.Health = total + 100;
        HudLast = -1; SaveLook(); Sub("~g~+" + amt + " HP");
    }

    // ---------------- وقعة الشخصية (دمية لثانية) ----------------
    void Dazed(Vector3 vel)
    {
        After(60, delegate
        {
            Ped p = P; if (p.IsDead) return;
            Function.Call(Hash.SET_PED_CAN_RAGDOLL, p.Handle, true);
            Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, 1300, 1600, 0, false, false, false);
            p.Velocity = vel * 0.7f + new Vector3(0f, 0f, 1.5f);
        });
        After(1300, OpenChuteIfHigh);
    }
    void OpenChuteIfHigh()
    {
        Ped p = P; if (p.IsDead || p.IsInVehicle()) return;
        if (Function.Call<float>(Hash.GET_ENTITY_HEIGHT_ABOVE_GROUND, p.Handle) < 25f) return;
        Function.Call(Hash.GIVE_WEAPON_TO_PED, p.Handle, unchecked((int)0xFBAB5776u), 1, false, true);
        Function.Call(Hash.FORCE_PED_TO_OPEN_PARACHUTE, p.Handle);
    }

    // ---------------- دخان/نار من ورا: تيت تيت تيت وبعدين بيطير ----------------
    DateTime LaunchT0 = DateTime.MinValue, BurnUntil = DateTime.MinValue; int LaunchStep; Vector3 LaunchAt;
    void Tone(int freq, int ms)
    {
        try
        {
            int sr = 22050, len = sr * ms / 1000;
            MemoryStream st = new MemoryStream(); BinaryWriter w = new BinaryWriter(st);
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + len * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(sr); w.Write(sr * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(len * 2);
            for (int i = 0; i < len; i++) w.Write((short)(Math.Sin(2 * Math.PI * freq * i / sr) * 22000));
            st.Position = 0;
            new SoundPlayer(st).Play();
        }
        catch { }
    }
    void StartLaunch()
    {
        if (LaunchT0 != DateTime.MinValue || P.IsDead) return;
        Ped p = P;
        if (p.IsInVehicle()) Function.Call(Hash.TASK_LEAVE_VEHICLE, p.Handle, p.CurrentVehicle.Handle, 16);
        LaunchT0 = DateTime.Now.AddMilliseconds(200); LaunchStep = -1;
    }
    void LaunchTick()
    {
        Ped p = P;
        if (DateTime.Now < BurnUntil && !p.IsDead && ++FireFr % 2 == 0)
        {
            Vector3 q = p.GetOffsetPosition(new Vector3(0f, -0.35f, -0.15f));
            Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
            Function.Call((Hash)0x6C38AF3693A69A91UL, "core");
            Function.Call(Hash.START_PARTICLE_FX_NON_LOOPED_AT_COORD, "veh_backfire", q.X, q.Y, q.Z, 0f, 0f, p.Heading, 1.6f, false, false, false);
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, q.X, q.Y, q.Z, 255, 120, 20, 5f, 5f);
        }
        if (LaunchT0 == DateTime.MinValue) return;
        if (p.IsDead) { p.IsPositionFrozen = false; LaunchT0 = DateTime.MinValue; return; }
        double t = (DateTime.Now - LaunchT0).TotalMilliseconds;
        if (t < 0) return;
        const double Cycle = 900;
        int step = (int)(t / Cycle);
        if (LaunchStep < 0)
        {
            LaunchAt = p.Position;
            BurnUntil = DateTime.Now.AddSeconds(6.0);
            Plume(p, new Vector3(0f, -0.3f, -0.1f), "exp_grd_flare", 1.6f, RandColor(), 6.0);
        }
        // دمية غايبة عن الوعي طول الوقت
        Function.Call(Hash.SET_PED_CAN_RAGDOLL, p.Handle, true);
        if (!p.IsRagdoll) Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, 4000, 4000, 0, false, false, false);
        if (step < 3)
        {
            if (step != LaunchStep) { LaunchStep = step; Tone(950 + step * 150, 180); }
            float lift = (float)Math.Sin(Math.PI * ((t % Cycle) / Cycle)) * (step + 1);
            Vector3 d = LaunchAt + new Vector3(0f, 0f, lift) - p.Position;
            p.Velocity = d * 8f;
            Txt((3 - step).ToString(), 0.5f, 0.35f, 2.2f, 255, 60, 40);
            return;
        }
        LaunchT0 = DateTime.MinValue;
        Tone(1500, 500);
        Function.Call(Hash.SET_PED_TO_RAGDOLL, p.Handle, 2000, 2500, 0, false, false, false);
        p.Velocity = p.ForwardVector * 8f + new Vector3(0f, 0f, 45f);
        After(2600, OpenChuteIfHigh);
    }

    DateTime ChuteNext = DateTime.MinValue;
    void ChuteTick()
    {
        if (DateTime.Now < ChuteNext || P.IsDead) return;
        ChuteNext = DateTime.Now.AddSeconds(1);
        int chute = unchecked((int)0xFBAB5776u);
        if (Function.Call<int>(Hash.GET_PED_PARACHUTE_STATE, P.Handle) <= 0 && !Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, P.Handle, chute, false))
            Function.Call(Hash.GIVE_WEAPON_TO_PED, P.Handle, chute, 1, false, false);
        Function.Call(Hash.SET_PLAYER_HAS_RESERVE_PARACHUTE, Game.Player.Handle);
    }

    void BhHold(Entity me)
    {
        // بيلف تحت الثقب لحد ما يخلص الوقت المحدد
        double a = DateTime.Now.TimeOfDay.TotalSeconds * 0.9;
        Vector3 d = Bh + new Vector3((float)Math.Cos(a) * 18f, (float)Math.Sin(a) * 18f, -26f) - me.Position;
        float l = d.Length();
        me.Velocity = l > 8f ? d / l * Math.Min(110f, 40f + l * 0.2f) : d * 3f;
    }
    void BhRelease()
    {
        Ped p = P; if (p.IsDead) return;
        Vector3 vel = Vector3.Zero;
        if (p.IsInVehicle()) Function.Call(Hash.TASK_LEAVE_VEHICLE, p.Handle, p.CurrentVehicle.Handle, 16);
        Dazed(vel);
    }

    // صورة الداعم بالسما (طبقة شفافة فوق خط الأفق)
    string SkyPic, SkyFor;
    void SkyDraw()
    {
        if (BhPic == null || MenuOn) return;
        if (SkyFor != BhPic)
        {
            SkyFor = BhPic; SkyPic = null;
            try
            {
                string fn = Path.Combine(Dir, "sky_" + Path.GetFileName(BhPic));
                if (!File.Exists(fn))
                {
                    string src = Path.Combine(Dir, BhId + ".png");
                    if (BhId == "" || !File.Exists(src)) src = CardOf(BhId);
                    using (Bitmap a = new Bitmap(src))
                    using (Bitmap small = new Bitmap(a, 24, 24))
                    using (Bitmap bm = new Bitmap(960, 540, PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(bm))
                        using (GraphicsPath gp = new GraphicsPath())
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = SmoothingMode.AntiAlias;
                            g.DrawImage(small, -60, -260, 1080, 1080);
                            gp.AddEllipse(270, 40, 420, 420);
                            g.SetClip(gp); g.DrawImage(a, 270, 40, 420, 420); g.ResetClip();
                            using (Pen o = new Pen(Color.FromArgb(255, 255, 140, 30), 8f)) g.DrawEllipse(o, 270, 40, 420, 420);
                        }
                        // شفافية، وبتتلاشى من تحت
                        for (int y = 0; y < bm.Height; y++)
                        {
                            int al = y < 400 ? 165 : 165 * (539 - y) / 139;
                            for (int x = 0; x < bm.Width; x++) { Color c = bm.GetPixel(x, y); bm.SetPixel(x, y, Color.FromArgb(c.A * al / 255, c.R, c.G, c.B)); }
                        }
                        bm.Save(fn, ImageFormat.Png);
                    }
                }
                SkyPic = fn;
            }
            catch { }
        }
        if (SkyPic == null) return;
        Vector3 rot = Function.Call<Vector3>(Hash.GET_GAMEPLAY_CAM_ROT, 2);
        float fov = Function.Call<float>(Hash.GET_GAMEPLAY_CAM_FOV);
        float ar = Function.Call<float>(Hash.GET_ASPECT_RATIO, false);
        float horizon = 0.5f + (float)(Math.Tan(rot.X * Math.PI / 180.0) / (2.0 * Math.Tan(fov * 0.5 * Math.PI / 180.0)));
        const float asp = 960f / 540f;
        float hN = ar / asp;
        if (horizon > 0.05f) DrawSpr(SkyPic, 0f, Math.Min(horizon, 1.15f) - hN, hN, asp, false);
    }

    string BhId = "", BhName = "", BhPic; DateTime BhTry = DateTime.MinValue;
    void BhDraw()
    {
        if (BhPic == null && DateTime.Now > BhTry)
        {
            BhTry = DateTime.Now.AddMilliseconds(500);
            try
            {
                string src = Path.Combine(Dir, BhId + ".png");
                if (BhId == "" || !File.Exists(src)) src = CardOf(BhId);
                if (src != null && File.Exists(src))
                {
                    string fn = Path.Combine(Dir, "bh_" + BhId + "_" + File.GetLastWriteTimeUtc(src).Ticks + ".png");
                    if (!File.Exists(fn))
                        using (Bitmap a = new Bitmap(src))
                        using (Bitmap bm = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
                        using (Graphics g = Graphics.FromImage(bm))
                        using (GraphicsPath gp = new GraphicsPath())
                        {
                            g.SmoothingMode = SmoothingMode.AntiAlias;
                            gp.AddEllipse(36, 36, 440, 440);
                            g.SetClip(gp); g.DrawImage(a, 36, 36, 440, 440); g.ResetClip();
                            using (Pen o = new Pen(Color.FromArgb(120, 150, 60, 255), 34f)) g.DrawEllipse(o, 30, 30, 452, 452);
                            using (Pen o = new Pen(Color.FromArgb(255, 255, 130, 20), 10f)) g.DrawEllipse(o, 36, 36, 440, 440);
                            bm.Save(fn, ImageFormat.Png);
                        }
                    BhPic = fn;
                }
            }
            catch { }
        }
        SkyDraw();
        float sx, sy;
        if (!Proj(Bh, out sx, out sy)) return;
        Vector3 cam = Function.Call<Vector3>(Hash.GET_GAMEPLAY_CAM_COORD);
        float fov = Function.Call<float>(Hash.GET_GAMEPLAY_CAM_FOV);
        float dist = Math.Max(1f, (Bh - cam).Length());
        float hN = Math.Max(0.09f, Math.Min(0.4f, 34f / (2f * dist * (float)Math.Tan(fov * 0.5 * Math.PI / 180.0))));
        float ar = Function.Call<float>(Hash.GET_ASPECT_RATIO, false);
        if (BhPic != null) DrawSpr(BhPic, sx - 0.5f * hN / ar, sy - hN * 0.5f, hN, 1f, false);
        if (BhName != "") Txt(BhName, sx, sy + hN * 0.5f, 0.5f, 255, 200, 90);
    }

    // النص العربي: اللعبة ما بتكتب عربي، فمنرسمه صورة
    readonly Dictionary<string, string> ArPng = new Dictionary<string, string>();
    bool ArText(string text, float xl, float y, float hN, int wpx, bool right)
    {
        try
        {
            string fn;
            string key = text + "|" + wpx + "|" + right;
            if (!ArPng.TryGetValue(key, out fn))
            {
                fn = Path.Combine(Dir, "ar_" + wpx + (right ? "r" : "l") + "_" + BitConverter.ToString(Encoding.UTF8.GetBytes(text)).Replace("-", "") + ".png");
                if (!File.Exists(fn))
                    using (Bitmap bm = new Bitmap(wpx, 64, PixelFormat.Format32bppArgb))
                    using (Graphics g = Graphics.FromImage(bm))
                    using (Font f = new Font("Segoe UI", 36f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (StringFormat sf = new StringFormat(StringFormatFlags.DirectionRightToLeft | StringFormatFlags.NoWrap))
                    {
                        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                        sf.Alignment = right ? StringAlignment.Near : StringAlignment.Far;
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString(text, f, Brushes.Black, new RectangleF(2, 2, wpx, 64), sf);
                        g.DrawString(text, f, Brushes.White, new RectangleF(0, 0, wpx, 64), sf);
                        bm.Save(fn, ImageFormat.Png);
                    }
                ArPng[key] = fn;
            }
            return DrawSpr(fn, xl, y, hN, wpx / 64f, false);
        }
        catch { return false; }
    }

    void ShowTick()
    {
        if (DateTime.Now < ShowUntil && Ok(ShowCar)) NitroFx(ShowCar, true);
    }

    void LookTick()
    {
        MorningTick(); ChuteTick(); PlumeTick(); ShowTick(); LaunchTick(); FastTick(); RouteTick(); HpHud();
    }

    void OnTick(object sender, EventArgs e)
    {
        if (!PtfxReq) { PtfxReq = true; Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core"); }
        for (int n = 0; n < 4; n++)
        {
            Dictionary<string, string> c = null;
            lock (L) { if (Q.Count > 0) c = Q.Dequeue(); }
            if (c == null) break;
            try { Deferred = false; Run(c); if (!Deferred) AddFeed(c); } catch (Exception ex) { Sub("ERR " + ex.Message); }
        }
        if (ListenOk && !ReadyShown) { ReadyShown = true; Sub("~g~OVERLYASMARO GTA ready (port 8767) ~w~- press ~y~F6~w~ for the menu (Mountain / Parkour / Race)"); }
        if (ListenErr != null && !ListenOk && !ErrShown) { ErrShown = true; Sub("~r~OVERLYASMARO: port 8767 is busy - fully restart GTA"); }
        Pump();
        if (P.IsDead) { if (!WasDead) { WasDead = true; Losses++; Wins--; if (MtOn) MtEnd = DateTime.Now.AddSeconds(MtBase); } }
        else if (WasDead) { WasDead = false; if (PkOn) PkRespawn(); else if (HasSpawn) TP(Spawn); else if (MtOn) TP(Top); if (Hp > 0) { P.MaxHealth = Hp + 100; P.Health = P.MaxHealth; } HudLast = -1; Plume(P, new Vector3(0f, -0.2f, -0.6f), "exp_grd_flare", 1.5f, RandColor(), 3.0); SmokeAtPos(P.Position, 2.4f); }
        Effects();
        Labels();
        DrawCp(); CpTick(); PkTick(); PickTick(); RTick(); PolTick();
        try { LookTick(); } catch { }
        if (Fx.ContainsKey("cage")) { int jl = (int)Math.Max(0, (CageUntil - DateTime.Now).TotalSeconds); Txt("JAIL TIME", 0.5f, 0.14f, 0.5f, 255, 255, 255); Txt((jl / 60).ToString("00") + ":" + (jl % 60).ToString("00"), 0.5f, 0.165f, 0.9f, 255, 170, 0); }
        if (!MtInit) { MtInit = true; MtEnd = DateTime.Now.AddSeconds(MtBase); Function.Call(Hash.SET_NEW_WAYPOINT, CpPos.X, CpPos.Y); }
        if (MtOn)
        {
            double s = (MtEnd - DateTime.Now).TotalSeconds;
            if (s <= 0) { MtEnd = DateTime.Now.AddSeconds(MtBase); Sub("~r~Time is up"); P.Kill(); }
            else
            {
                bool last = s <= 60; float sz = last ? 1.1f + (float)(60 - s) / 60f * 1.1f : 1.1f;
                Txt("MOUNTAIN  " + ((int)s / 60).ToString("00") + ":" + ((int)s % 60).ToString("00"), 0.5f, 0.02f, sz, 255, last ? 30 : 210, last ? 30 : 60);
            }
        }
        if (Fr % 60 == 0)
        {
            for (int i = Junks.Count - 1; i >= 0; i--)
            {
                Junk j = Junks[i];
                if (!Ok(j.E)) { Junks.RemoveAt(i); continue; }
                if (DateTime.Now > j.Until) { if (j.Del) j.E.Delete(); else j.E.MarkAsNoLongerNeeded(); Junks.RemoveAt(i); }
            }
        }
    }

    // =====================================================================
    //  POLICE MODE + F6 MENU  (مود الشرطة + قائمة F6)
    //  F6 = قائمة | فوق/تحت = تحديد | يمين/يسار = تغيير | Enter = تأكيد
    //  وقت مود الشرطة: UP شرطة / RIGHT سوات / LEFT هليكوبتر / DOWN وجهة لأقرب منطقة عصابة
    // =====================================================================
    class GZone
    {
        public Vector3 C; public string Owner; public float Rad = 70f, Power = 20f, Cap; public int Blip, Ally, Made;
        public bool Spawned, Fort, ZOk;
        public List<Ped> Men = new List<Ped>();
        public DateTime NextAdd = DateTime.MinValue, NextAggro = DateTime.MinValue;
    }
    class PUnit
    {
        public int Kind; public Vehicle V; public int MHash, Mode = -1;
        public List<Ped> Crew = new List<Ped>();
        public DateTime Next = DateTime.MinValue, EscortRe = DateTime.MinValue, DropAt = DateTime.MinValue;
        public bool Out, Dropped, Landed;
    }

    bool MenuOn; int MSel, MtIdx = 4, PolIdx;
    static readonly int[] MtOpts = { 0, 5, 10, 15, 20, 30, 45, 60 };
    static readonly int[] PolOpts = { 0, 5, 10, 15, 20, 30, 45, 60 };
    const int MRows = 13;
    bool PolOn, PolGrp, Coup, EnemyNear;
    int GangLvl = 2, GangGrp, CopGrp, PolFreed, PolAllyId, PolGangNo;
    DateTime PolEnd = DateTime.MinValue, PolLastZ = DateTime.Now, PolNextZone = DateTime.MinValue, PolNextAlly = DateTime.MinValue, CoupNext = DateTime.MinValue, PolErrAt = DateTime.MinValue;
    readonly DateTime[] PolCd = new DateTime[3];
    readonly List<GZone> Zones = new List<GZone>();
    readonly List<PUnit> Units = new List<PUnit>();
    readonly List<Entity> CoupStuff = new List<Entity>();
    readonly List<int> BlipPool = new List<int>();
    static readonly Vector3[] GangSpots = {
        new Vector3(110f, -1940f, 21f), new Vector3(-180f, -1580f, 33f), new Vector3(420f, -1790f, 28f), new Vector3(850f, -1000f, 28f),
        new Vector3(1120f, -640f, 58f), new Vector3(300f, -600f, 43f), new Vector3(200f, -900f, 30f), new Vector3(-700f, -100f, 38f),
        new Vector3(300f, 200f, 104f), new Vector3(-1200f, -1500f, 4f), new Vector3(-1600f, -600f, 30f), new Vector3(-500f, -1500f, 12f),
        new Vector3(1200f, -1500f, 35f), new Vector3(-1300f, -300f, 40f), new Vector3(800f, 200f, 80f), new Vector3(-100f, -1100f, 26f),
        new Vector3(1850f, 3680f, 35f), new Vector3(-100f, 6200f, 32f), new Vector3(1700f, 4800f, 43f), new Vector3(600f, 2700f, 42f)
    };
    static readonly string[] GangPeds = { "g_m_y_ballaeast_01", "g_m_y_ballaorig_01", "g_m_y_ballasout_01", "g_m_y_famca_01", "g_m_y_famdnf_01", "g_m_y_famfor_01", "g_m_y_mexgoon_01", "g_m_y_mexgoon_02", "g_m_y_salvagoon_01" };

    void PolErr(string w, Exception ex)
    {
        if (DateTime.Now < PolErrAt) return;
        PolErrAt = DateTime.Now.AddSeconds(6);
        Sub("~r~" + w + " error: " + ex.Message);
    }
    float D2(Vector3 a, Vector3 b) { float dx = a.X - b.X, dy = a.Y - b.Y; return (float)Math.Sqrt(dx * dx + dy * dy); }

    // ---------------- القائمة (أعلى الشمال) ----------------
    void MenuKey(KeyEventArgs e)
    {
        Keys k = e.KeyCode;
        if (k == Keys.F6 || k == Keys.Escape || k == Keys.Back) { MenuOn = false; return; }
        int dg = k >= Keys.D1 && k <= Keys.D4 ? (int)k - (int)Keys.D0 : -1;
        if (dg >= 1 && dg <= 4) { MSel = dg - 1; MenuDo(MSel); return; }
        if (k == Keys.Up) MSel = (MSel + MRows - 1) % MRows;
        else if (k == Keys.Down) MSel = (MSel + 1) % MRows;
        else if (k == Keys.Left) MenuAdj(-1);
        else if (k == Keys.Right) MenuAdj(1);
        else if (k == Keys.Return) MenuDo(MSel);
    }
    void MenuAdj(int d)
    {
        if (MSel == 0) MtIdx = (MtIdx + MtOpts.Length + d) % MtOpts.Length;
        else if (MSel == 3) RLaps = Math.Max(1, Math.Min(10, RLaps + d));
        else if (MSel == 4) { WxMode = (WxMode + 5 + d) % 5; if (WxMode != 0) MountainLook(); else MorningOff(); SaveLook(); }
        else if (MSel == 5) { int i = CharIdx(); SwitchChar(i < 0 ? 0 : (i + 3 + d) % 3); }
        else if (MSel == 6) RandomClothes();
        else if (MSel == 7) SetHp(HpShown() + 100 * d);
        else if (MSel == 8) { int i = Array.IndexOf(GiftHpOpts, GiftHp); if (i < 0) i = 6; GiftHp = GiftHpOpts[Math.Max(0, Math.Min(GiftHpOpts.Length - 1, i + d))]; SaveLook(); }
        else if (MSel == 9) ToggleFast();
        else if (MSel == 10) { Lang = 1 - Lang; SaveLook(); }
    }
    void MenuDo(int row)
    {
        if (row == 0)
        {
            MenuOn = false; LeaveDownhill(); RStop(); ExitParkour(); ModeChosen = true;
            int m = MtOpts[MtIdx];
            if (m == 0) { MtOn = false; Sub("~y~Mountain timer OFF"); }
            else { Dictionary<string, string> c = new Dictionary<string, string>(); c["a"] = "mt_start"; c["t"] = m.ToString(); Run(c); }
        }
        else if (row == 1) { OpenDownhill(); }
        else if (row == 2) { MenuOn = false; LeaveDownhill(); RStop(); if (InPk()) ExitParkour(); else { ModeChosen = true; StartParkour(); } }
        else if (row == 3) { MenuOn = false; LeaveDownhill(); ExitParkour(); ModeChosen = true; REnter(); }
        else if (row < 11) MenuAdj(1);
        else if (row == 11)
        {
            MenuOn = false;
            if (AsmaroDownhill.Inst != null && AsmaroDownhill.Inst.Active) AsmaroDownhill.Inst.MenuCar();
            else { Vehicle n = GiveCar(ModCars); if (n != null) Tune(n); }
        }
        else MenuOn = false;
    }
    void TxtL(string s, float x, float y, float sc, int r, int g, int b)
    {
        Function.Call(Hash.SET_TEXT_FONT, 4);
        Function.Call(Hash.SET_TEXT_SCALE, 0f, sc);
        Function.Call(Hash.SET_TEXT_COLOUR, r, g, b, 255);
        Function.Call(Hash.SET_TEXT_OUTLINE);
        Function.Call(Hash.SET_TEXT_CENTRE, false);
        Function.Call((Hash)0x25FBB336DF1804CBUL, "STRING");
        Function.Call((Hash)0x6C188BE134E074AAUL, s);
        Function.Call((Hash)0xCD015E5BB0D96A57UL, x, y, 0);
    }
    // ---------------- ربط قائمة أسمارو داون هيل (بآخر هالملف) ----------------
    static bool Shared(string key) { object o = AppDomain.CurrentDomain.GetData(key); return o is bool && (bool)o; }
    static void Share(string key, object v) { AppDomain.CurrentDomain.SetData(key, v); }
    void OpenDownhill()
    {
        if (!Shared("asmaro.dh.ready")) { Sub("~r~Downhill is not ready"); return; }
        MenuOn = false; if (InPk()) ExitParkour(); Share("asmaro.lang", Lang); Share("asmaro.dh.open", true);
    }
    void LeaveDownhill() { if (AsmaroDownhill.Inst != null) AsmaroDownhill.Inst.Leave(); }
    void DownhillSync()
    {
        Share("asmaro.lang", Lang);
        if (Shared("asmaro.f6.open")) { Share("asmaro.f6.open", false); MenuOn = true; }
        if (Shared("asmaro.dh.enter")) { Share("asmaro.dh.enter", false); RStop(); ExitParkour(); MtOn = false; ModeChosen = true; }
    }

    void MenuDraw()
    {
        const float X = 0.016f, W = 0.245f, Y = 0.030f, RH = 0.041f;
        float cx = X + W / 2f, H = 0.075f + MRows * RH + 0.038f;
        Rect(cx, Y + H / 2f, W, H, 10, 10, 14, 215);
        Rect(cx, Y + 0.033f, W, 0.066f, 120, 8, 16, 235);
        Rect(cx, Y + 0.067f, W, 0.004f, 255, 45, 55, 255);
        Rect(X + 0.002f, Y + H / 2f, 0.004f, H, 255, 45, 55, 255);
        Txt("OVERLYASMARO", cx, Y + 0.008f, 0.72f, 255, 255, 255);
        int m = MtOpts[MtIdx], ci = CharIdx();
        string[] names = { "MOUNTAIN", "ASMARO DOWNHILL", "PARKOUR", "AIRPORT RACE", "WEATHER", "CHARACTER", "CLOTHES", "HEALTH (HP)", "GIFT HP +", "SPEED + JUMP", "LANGUAGE", "ADD CAR", "CLOSE" };
        string[] arNames = { "الجبل", "أسمارو داون هيل", "الباركور", "سباق المطار", "الطقس", "الشخصية", "الملابس", "الدم", "زيادة الهدية", "السرعة والنطة", "اللغة", "إضافة سيارة", "إغلاق" };
        bool ar = Lang == 1, inPk = InPk();
        string[] vals = { "< " + (m == 0 ? "OFF" : m + " min") + " >", "OPEN", inPk ? "EXIT" : "PLAY", "< " + RLaps + " laps >", "< " + WxEn[WxMode] + " >",
            "< " + (ci < 0 ? "?" : CharNames[ci]) + " >", "CHANGE", "< " + HpShown() + " >", "< +" + GiftHp + " >", FastOn ? "ON" : "OFF", "< ENGLISH >", "SPAWN", "" };
        string[] arVals = { null, "افتح", inPk ? "خروج" : "إلعب", null, WxAr[WxMode], null, "غيّر", null, null, FastOn ? "شغّال" : "مطفي", "عربي", "نزّل", null };
        for (int i = 0; i < MRows; i++)
        {
            float y = Y + 0.078f + i * RH;
            bool sel = i == MSel;
            if (sel) { Rect(cx, y + 0.017f, W - 0.008f, RH - 0.003f, 200, 20, 35, 190); Rect(X + W - 0.004f, y + 0.017f, 0.003f, RH - 0.003f, 255, 255, 255, 255); }
            float asp = Function.Call<float>(Hash.GET_ASPECT_RATIO, false);
            const float TH = 0.034f;
            bool drawn = ar && ArText(arNames[i], X + W - 0.010f - TH * 6f / asp, y, TH, 384, true);
            if (!drawn) TxtL(names[i], X + 0.012f, y, 0.42f, 255, 255, 255);
            float vx = drawn ? X + 0.012f : X + 0.155f;
            if (!(drawn && arVals[i] != null && ArText(arVals[i], vx, y, TH, 192, false)))
                TxtL(vals[i], vx, y, 0.42f, 255, sel ? 255 : 190, sel ? 255 : 90);
        }
        TxtL("ARROWS  move / change     ENTER     F6", X + 0.012f, Y + H - 0.030f, 0.30f, 170, 170, 180);
    }

    // ---------------- تشغيل/إيقاف مود الشرطة ----------------
    void Rel(int r, int a, int b) { Function.Call((Hash)0xBF25EB89375A37ADUL, r, a, b); }
    void PolInitGroups()
    {
        if (PolGrp) return;
        Function.Call((Hash)0xF372BC22FCB88606UL, "ASM_GANG", new OutputArgument());
        Function.Call((Hash)0xF372BC22FCB88606UL, "ASM_COP", new OutputArgument());
        GangGrp = Hs("ASM_GANG"); CopGrp = Hs("ASM_COP"); int pl = Hs("PLAYER");
        Rel(5, GangGrp, pl); Rel(5, pl, GangGrp); Rel(5, GangGrp, CopGrp); Rel(5, CopGrp, GangGrp); Rel(0, CopGrp, pl); Rel(0, pl, CopGrp);
        PolGrp = true;
    }
    void PolToggle() { if (PolOn) { PolStop(); Sub("~y~POLICE MODE OFF"); } else PolStart(); }
    void PolStart()
    {
        Sub("~y~Police mode removed"); if (!PolOn) return;
        PolInitGroups();
        PolOn = true; PolFreed = 0; Coup = false; PolAllyId = 0; PolGangNo = 0; PolLastZ = DateTime.Now;
        Zones.Clear();
        int n = 2 + GangLvl;
        for (int i = 0; i < n; i++) PAddZone(null, false);
        DateTime now = DateTime.Now;
        PolNextZone = now.AddSeconds(Math.Max(25, 80 - GangLvl * 10)); PolNextAlly = now.AddSeconds(25); CoupNext = now.AddSeconds(30);
        PolEnd = PolOpts[PolIdx] > 0 ? now.AddMinutes(PolOpts[PolIdx]) : DateTime.MinValue;
        PWaypoint();
        Sub("~b~POLICE MODE ON~w~  UP police / RIGHT swat / LEFT heli / DOWN waypoint");
    }
    void PolStop()
    {
        PolOn = false; Coup = false;
        foreach (GZone z in Zones) { PClearMen(z); PBlipFree(z.Blip); z.Blip = 0; }
        Zones.Clear();
        foreach (PUnit u in Units) PRelease(u, true);
        Units.Clear();
        foreach (Entity en in CoupStuff) { try { if (Ok(en)) en.Delete(); } catch { } }
        CoupStuff.Clear();
    }
    void PRelease(PUnit u, bool del)
    {
        foreach (Ped c in u.Crew) { try { if (Ok(c)) { if (del) c.Delete(); else c.MarkAsNoLongerNeeded(); } } catch { } }
        try { if (Ok(u.V)) { if (del) u.V.Delete(); else u.V.MarkAsNoLongerNeeded(); } } catch { }
    }

    // ---------------- أدوات إنشاء ----------------
    Ped PMk(string model, Vector3 pos, string weapon, int grp)
    {
        Model md = new Model(model);
        if (!md.IsValid) return null;
        md.Request(3000);
        Ped ped = World.CreatePed(md, pos);
        if (ped != null) Spawned(ped, 2.4f);
        md.MarkAsNoLongerNeeded();
        if (ped == null) return null;
        Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, ped.Handle, true, true);
        Function.Call(Hash.SET_PED_RELATIONSHIP_GROUP_HASH, ped.Handle, grp);
        if (weapon != null) Function.Call(Hash.GIVE_WEAPON_TO_PED, ped.Handle, Hs(weapon), 999, false, true);
        Function.Call((Hash)0x7AEFB85C1D49DEB6UL, ped.Handle, 45);
        Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped.Handle, 46, true);
        Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped.Handle, 5, true);
        Keep(ped);
        return ped;
    }
    Vehicle PMkVeh(string m, Vector3 pos, float hd)
    {
        Model md = new Model(m);
        if (!md.IsValid) return null;
        md.Request(3000);
        Vehicle v = World.CreateVehicle(md, pos, hd);
        md.MarkAsNoLongerNeeded();
        if (v == null) return null;
        Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, v.Handle, true, true);
        if (v != null) Spawned(v, 4.6f);
        return v;
    }
    int PBlipNew(Vector3 c)
    {
        int b;
        if (BlipPool.Count > 0) { b = BlipPool[BlipPool.Count - 1]; BlipPool.RemoveAt(BlipPool.Count - 1); Function.Call((Hash)0xAE2AF67E9D9AF65DUL, b, c.X, c.Y, c.Z); }
        else b = Function.Call<int>((Hash)0x46818D79B1F7499AUL, c.X, c.Y, c.Z, 100f);
        Function.Call((Hash)0x45FF974EEE1C8734UL, b, 120);
        return b;
    }
    void PBlipFree(int b) { if (b == 0) return; Function.Call((Hash)0x45FF974EEE1C8734UL, b, 0); BlipPool.Add(b); }
    void PBlipCol(int b, int col) { if (b != 0) Function.Call((Hash)0x03D7FB09E75D6B7EUL, b, col); }
    void PClearMen(GZone z)
    {
        int alive = 0;
        foreach (Ped m in z.Men) { try { if (Ok(m)) { if (!m.IsDead) alive++; m.Delete(); } } catch { } }
        z.Men.Clear(); z.Made = Math.Max(0, z.Made - alive);
    }

    // ---------------- مناطق العصابات ----------------
    GZone PAddZone(string owner, bool announce)
    {
        if (Zones.Count >= 10) return null;
        Vector3 pp = P.Position; Vector3 pick = Vector3.Zero; bool found = false;
        for (int t = 0; t < 40 && !found; t++)
        {
            Vector3 s = GangSpots[R.Next(GangSpots.Length)] + new Vector3(Rf(-140f, 140f), Rf(-140f, 140f), 0f);
            if (D2(s, pp) < 300f) continue;
            bool ok = true;
            foreach (GZone o in Zones) if (D2(o.C, s) < 450f) { ok = false; break; }
            if (ok) { pick = s; found = true; }
        }
        if (!found) return null;
        GZone z = new GZone();
        Vector3 st = World.GetNextPositionOnStreet(new Vector3(pick.X, pick.Y, pick.Z));
        if ((st.X == 0f && st.Y == 0f) || D2(st, pick) > 400f) { z.C = new Vector3(pick.X, pick.Y, pick.Z); z.ZOk = false; }
        else { z.C = st; z.ZOk = true; }
        if (owner == null) owner = "GANG " + (++PolGangNo);
        z.Owner = owner; z.Power = 20f + Rf(0f, 15f);
        z.Blip = PBlipNew(z.C); PBlipCol(z.Blip, 5);
        Zones.Add(z);
        if (announce) Sub("~r~New gang zone: " + owner);
        return z;
    }
    void PBoostOwner(string u, int n)
    {
        if (u == null || u == "") return;
        foreach (GZone z in Zones)
            if (string.Equals(z.Owner, u, StringComparison.OrdinalIgnoreCase)) { z.Power = Math.Min(100f, z.Power + 25f * n); Sub("~r~" + z.Owner + " gang got stronger"); return; }
        GZone nz = PAddZone(u, true);
        if (nz != null) nz.Power = Math.Min(100f, 35f + 15f * n);
    }
    bool PSpawnGang(GZone z)
    {
        double a = R.NextDouble() * 6.283; float rr = Rf(5f, z.Rad * 0.8f);
        float x = z.C.X + (float)Math.Cos(a) * rr, y = z.C.Y + (float)Math.Sin(a) * rr, gz;
        if (!z.ZOk)
        {
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, z.C.X, z.C.Y, 100f);
            float g0;
            if (Gz(z.C.X, z.C.Y, 150f, out g0)) { z.C = new Vector3(z.C.X, z.C.Y, g0); z.ZOk = true; }
            else return false;
        }
        Gz(x, y, z.C.Z, out gz);
        string w = z.Power < 35f ? "weapon_pistol" : (z.Power < 65f ? (R.Next(2) == 0 ? "weapon_smg" : "weapon_pumpshotgun") : (R.Next(2) == 0 ? "weapon_carbinerifle" : "weapon_assaultrifle"));
        Ped m = PMk(GangPeds[R.Next(GangPeds.Length)], new Vector3(x, y, gz + 0.6f), w, GangGrp);
        if (m == null) return false;
        z.Men.Add(m); z.Made++;
        if (z.Power >= 65f) Function.Call((Hash)0x5BA652A0CD14DF2FUL, m.Handle, 50);
        return true;
    }
    void PCapture(int i)
    {
        GZone z = Zones[i];
        int win = z.Fort ? 2 : 1;
        Wins += win; PolFreed++;
        PClearMen(z); PBlipFree(z.Blip); z.Blip = 0;
        int ally = z.Ally; Zones.RemoveAt(i);
        if (ally != 0)
        {
            int cnt = 0;
            foreach (GZone o in Zones) if (o.Ally == ally) cnt++;
            if (cnt <= 1) foreach (GZone o in Zones) if (o.Ally == ally) o.Ally = 0;
        }
        Sub("~g~ZONE LIBERATED: " + z.Owner + "   +" + win + " WIN");
    }
    int PWant(GZone z) { return Math.Min(14, 3 + GangLvl + (int)(z.Power / 20f)); }

    void PolZones()
    {
        DateTime now = DateTime.Now;
        double dt = Math.Min(2.0, (now - PolLastZ).TotalSeconds); PolLastZ = now;
        Ped p = P; Vector3 pp = p.Position; bool dead = p.IsDead;
        EnemyNear = false;
        for (int i = Zones.Count - 1; i >= 0; i--)
        {
            GZone z = Zones[i];
            float rate = 0.25f + 0.15f * GangLvl; if (z.Ally != 0) rate *= 1.3f;
            if (z.Cap <= 0f) z.Power = Math.Min(100f, z.Power + rate * (float)dt);
            z.Fort = z.Power >= 99.9f;
            z.Rad = 60f + z.Power * 0.5f;
            float d = D2(pp, z.C);
            if (!z.Spawned && d < 260f && !dead) z.Spawned = true;
            else if (z.Spawned && d > 480f) { PClearMen(z); z.Spawned = false; }
            int alive = 0; int want = PWant(z);
            if (z.Spawned)
            {
                for (int k = z.Men.Count - 1; k >= 0; k--)
                {
                    Ped m = z.Men[k];
                    if (!Ok(m)) { z.Men.RemoveAt(k); continue; }
                    if (m.IsDead) { m.MarkAsNoLongerNeeded(); z.Men.RemoveAt(k); continue; }
                    alive++;
                    if (m.Position.DistanceTo(pp) < 70f) EnemyNear = true;
                }
                if (z.Made < want && now >= z.NextAdd && !dead)
                {
                    z.NextAdd = now.AddSeconds(z.Power >= 99f ? 3.0 : 1.2);
                    for (int n = 0; n < 3 && z.Made < want; n++) { if (!PSpawnGang(z)) break; alive++; }
                }
                if (d < 110f && now >= z.NextAggro)
                {
                    z.NextAggro = now.AddSeconds(6);
                    foreach (Ped m in z.Men) if (Ok(m) && !m.IsDead) Function.Call((Hash)0x7BF835BB9E2698C8UL, m.Handle, 140f, 0);
                }
            }
            if (!dead && z.Spawned && z.ZOk && d < z.Rad && alive <= 1 && z.Made >= want) z.Cap += (float)(dt * 8.0);
            else z.Cap = Math.Max(0f, z.Cap - (float)(dt * 3.0));
            if (z.Cap >= 100f) { PCapture(i); continue; }
            PBlipCol(z.Blip, z.Power >= 99f ? 1 : (z.Power >= 50f ? 17 : 5));
        }
        // منطقة جديدة كل فترة
        if (now >= PolNextZone)
        {
            PolNextZone = now.AddSeconds(Math.Max(25, 80 - GangLvl * 10));
            if (Zones.Count < 4 + GangLvl) PAddZone(null, true);
        }
        // تحالف العصابات
        if (now >= PolNextAlly)
        {
            PolNextAlly = now.AddSeconds(20);
            bool done = false;
            for (int a = 0; a < Zones.Count && !done; a++)
                for (int b = a + 1; b < Zones.Count && !done; b++)
                {
                    GZone za = Zones[a], zb = Zones[b];
                    if (za.Ally != 0 && za.Ally == zb.Ally) continue;
                    if (za.Power >= 55f && zb.Power >= 55f && D2(za.C, zb.C) < 3500f)
                    {
                        int oa = za.Ally, ob = zb.Ally;
                        int id = oa != 0 ? oa : (ob != 0 ? ob : ++PolAllyId);
                        foreach (GZone o in Zones) if ((oa != 0 && o.Ally == oa) || (ob != 0 && o.Ally == ob)) o.Ally = id;
                        za.Ally = id; zb.Ally = id;
                        Sub("~r~GANGS ALLIED: " + za.Owner + " + " + zb.Owner);
                        done = true;
                    }
                }
        }
        // انقلاب: تحالف قوي = هجمات على اللاعب
        bool coup = false;
        for (int a = 0; a < Zones.Count && !coup; a++)
        {
            if (Zones[a].Ally == 0) continue;
            int cnt = 0; float sum = 0f;
            foreach (GZone o in Zones) if (o.Ally == Zones[a].Ally) { cnt++; sum += o.Power; }
            if (cnt >= 2 && sum / cnt >= 85f) coup = true;
        }
        if (coup && !Coup) { Sub("~r~COUP! Allied gangs are attacking - liberate their zones!"); CoupNext = now.AddSeconds(8); }
        Coup = coup;
        if (Coup && now >= CoupNext && !dead)
        {
            CoupNext = now.AddSeconds(Math.Max(12, 28 - GangLvl * 3));
            PCoupCar();
        }
        // تنظيف كيانات الانقلاب
        for (int i = CoupStuff.Count - 1; i >= 0; i--)
        {
            Entity en = CoupStuff[i];
            if (!Ok(en)) { CoupStuff.RemoveAt(i); continue; }
            if (en.Position.DistanceTo(pp) > 600f || (!Coup && en.Position.DistanceTo(pp) > 250f)) { try { en.Delete(); } catch { } CoupStuff.RemoveAt(i); }
        }
    }
    void PCoupCar()
    {
        if (CoupStuff.Count > 24) return;
        Vector3 pp = P.Position; double an = R.NextDouble() * 6.283;
        Vector3 pos = World.GetNextPositionOnStreet(pp + new Vector3((float)Math.Cos(an) * 150f, (float)Math.Sin(an) * 150f, 0f));
        if (pos.X == 0f && pos.Y == 0f) return;
        string[] ms = { "baller", "buccaneer", "granger", "sultan" };
        Vehicle v = PMkVeh(ms[R.Next(ms.Length)], pos, Head(pp - pos));
        if (v == null) return;
        CoupStuff.Add(v);
        VehicleSeat[] seats = { VehicleSeat.Driver, VehicleSeat.Passenger, VehicleSeat.LeftRear };
        for (int i = 0; i < 3; i++)
        {
            Ped m = PMk(GangPeds[R.Next(GangPeds.Length)], pos + new Vector3(0f, 0f, 1.2f), i == 0 ? "weapon_pistol" : "weapon_smg", GangGrp);
            if (m == null) continue;
            m.SetIntoVehicle(v, seats[i]); CoupStuff.Add(m);
            if (i == 0) Function.Call(Hash.TASK_VEHICLE_CHASE, m.Handle, P.Handle);
            else Function.Call(Hash.TASK_COMBAT_PED, m.Handle, P.Handle, 0, 16);
        }
    }

    // ---------------- وحدات الشرطة (استدعاء) ----------------
    void PolKey(KeyEventArgs e)
    {
        Keys k = e.KeyCode;
        if (k == Keys.Up) PSummon(0);
        else if (k == Keys.Right) PSummon(1);
        else if (k == Keys.Left) PSummon(2);
        else if (k == Keys.Down) PWaypoint();
    }
    void PWaypoint()
    {
        GZone best = null; float bd = 1e9f; Vector3 pp = P.Position;
        foreach (GZone z in Zones) { float d = D2(pp, z.C); if (d < bd) { bd = d; best = z; } }
        if (best == null) { Sub("~y~No gang zones right now"); return; }
        Function.Call(Hash.SET_NEW_WAYPOINT, best.C.X, best.C.Y);
        Sub("~y~Waypoint: nearest gang zone (" + best.Owner + ")");
    }
    bool PSummon(int kind)
    {
        DateTime now = DateTime.Now;
        if (now < PolCd[kind]) return false;
        PolCd[kind] = now.AddSeconds(kind == 0 ? 2 : (kind == 1 ? 6 : 20));
        while (Units.Count >= 12) { PRelease(Units[0], true); Units.RemoveAt(0); }
        PUnit u = kind == 2 ? PMakeHeli() : PMakeCar(kind);
        if (u == null) { Sub("~r~Unit failed to spawn"); return false; }
        Units.Add(u);
        Sub(kind == 0 ? "~b~Police car on the way" : (kind == 1 ? "~b~SWAT team on the way" : "~b~Helicopter on the way"));
        return true;
    }
    PUnit PMakeCar(int kind)
    {
        string[] cars = kind == 0 ? new string[] { "police", "police2", "police3" } : new string[] { "fbi2", "fbi" };
        string vm = cars[R.Next(cars.Length)];
        Vector3 pp = P.Position; Vector3 fw = P.ForwardVector;
        Vector3 pos = World.GetNextPositionOnStreet(pp - fw * 60f + new Vector3(Rf(-12f, 12f), Rf(-12f, 12f), 0f));
        if (pos.X == 0f && pos.Y == 0f) pos = pp - fw * 8f + new Vector3(0f, 0f, 1f);
        Vehicle v = PMkVeh(vm, pos, Head(pp - pos));
        if (v == null) return null;
        PUnit u = new PUnit(); u.Kind = kind; u.V = v; u.MHash = Hs(vm);
        string pm = kind == 0 ? "s_m_y_cop_01" : "s_m_y_swat_01";
        string wp = kind == 0 ? "weapon_combatpistol" : "weapon_carbinerifle";
        VehicleSeat[] seats = { VehicleSeat.Driver, VehicleSeat.Passenger, VehicleSeat.LeftRear, VehicleSeat.RightRear };
        int n = kind == 0 ? 2 : 4;
        for (int i = 0; i < n; i++)
        {
            Ped c = PMk(pm, pos + new Vector3(0f, 0f, 1.2f), (kind == 1 && i == 1) ? "weapon_pumpshotgun" : wp, CopGrp);
            if (c == null) continue;
            c.SetIntoVehicle(v, seats[i]);
            if (kind == 1) { c.MaxHealth = 250; c.Health = 250; Function.Call((Hash)0x5BA652A0CD14DF2FUL, c.Handle, 100); }
            u.Crew.Add(c);
        }
        if (u.Crew.Count == 0) { v.Delete(); return null; }
        if (kind == 0) Function.Call((Hash)0xF4924635A19EB37DUL, v.Handle, true);
        SmokeAtPos(pos, 3f);
        return u;
    }
    PUnit PMakeHeli()
    {
        Vector3 pp = P.Position;
        Vector3 pos = pp + new Vector3(Rf(-120f, 120f), Rf(-120f, 120f), 70f);
        Vehicle v = PMkVeh("polmav", pos, Head(pp - pos));
        if (v == null) return null;
        Function.Call((Hash)0xA178472EBB8AE60DUL, v.Handle);
        PUnit u = new PUnit(); u.Kind = 2; u.V = v; u.MHash = Hs("polmav");
        Ped pil = PMk("s_m_y_pilot_01", pos, null, CopGrp);
        if (pil == null) pil = PMk("s_m_y_cop_01", pos, null, CopGrp);
        if (pil == null) { v.Delete(); return null; }
        pil.SetIntoVehicle(v, VehicleSeat.Driver); u.Crew.Add(pil);
        VehicleSeat[] seats = { VehicleSeat.Passenger, VehicleSeat.LeftRear, VehicleSeat.RightRear };
        for (int i = 0; i < 3; i++)
        {
            Ped c = PMk("s_m_y_swat_01", pos, "weapon_carbinerifle", CopGrp);
            if (c == null) continue;
            c.SetIntoVehicle(v, seats[i]);
            c.MaxHealth = 250; c.Health = 250; Function.Call((Hash)0x5BA652A0CD14DF2FUL, c.Handle, 100);
            u.Crew.Add(c);
        }
        return u;
    }

    // ---------------- سلوك الوحدات ----------------
    float UDist(PUnit u, Vector3 pp)
    {
        if (Ok(u.V) && !u.Out) return u.V.Position.DistanceTo(pp);
        foreach (Ped c in u.Crew) if (Ok(c) && !c.IsDead) return c.Position.DistanceTo(pp);
        return 0f;
    }
    void PWarp(PUnit u)
    {
        Vector3 pp = P.Position; Vector3 fw = P.ForwardVector;
        if (u.Kind == 2) { if (Ok(u.V)) u.V.Position = pp + new Vector3(Rf(-60f, 60f), Rf(-60f, 60f), 60f); return; }
        Vector3 pos = World.GetNextPositionOnStreet(pp - fw * 60f + new Vector3(Rf(-15f, 15f), Rf(-15f, 15f), 0f));
        if (pos.X == 0f && pos.Y == 0f) pos = pp - fw * 10f;
        if (Ok(u.V) && !u.Out) { u.V.Position = pos + new Vector3(0f, 0f, 0.6f); u.V.Heading = Head(pp - pos); u.Mode = -1; SmokeAtPos(pos, 3f); }
        else foreach (Ped c in u.Crew) if (Ok(c) && !c.IsDead && !c.IsInVehicle()) c.Position = pp - fw * 3f + new Vector3(Rf(-2f, 2f), Rf(-2f, 2f), 0.3f);
    }
    void PDismount(PUnit u)
    {
        int grp = Function.Call<int>(Hash.GET_PLAYER_GROUP, Game.Player.Handle);
        foreach (Ped c in u.Crew)
        {
            if (!Ok(c) || c.IsDead) continue;
            Function.Call(Hash.TASK_LEAVE_VEHICLE, c.Handle, u.V.Handle, 0);
            Function.Call(Hash.SET_PED_AS_GROUP_MEMBER, c.Handle, grp);
        }
        u.Out = true; u.Mode = 3;
    }
    void PBoard(PUnit u)
    {
        if (!Ok(u.V)) return;
        VehicleSeat[] seats = { VehicleSeat.Driver, VehicleSeat.Passenger, VehicleSeat.LeftRear, VehicleSeat.RightRear };
        for (int i = 0; i < u.Crew.Count && i < 4; i++)
        {
            Ped c = u.Crew[i];
            if (!Ok(c) || c.IsDead || c.IsInVehicle()) continue;
            if (c.Position.DistanceTo(u.V.Position) > 150f) continue;
            Function.Call((Hash)0xED74007FFB146BC2UL, c.Handle);
            c.SetIntoVehicle(u.V, seats[i]);
        }
        u.Out = false; u.Mode = -1;
    }
    void PShoot(PUnit u)
    {
        Ped drv = Ok(u.V) ? u.V.Driver : null;
        foreach (Ped c in u.Crew)
        {
            if (!Ok(c) || c.IsDead) continue;
            if (drv != null && c == drv) continue;
            Function.Call((Hash)0x7BF835BB9E2698C8UL, c.Handle, 60f, 0);
        }
    }
    void PHeli(PUnit u, Vector3 pp, DateTime now)
    {
        if (!Ok(u.V)) return;
        Ped pilot = u.V.Driver;
        if (pilot != null && Ok(pilot) && !pilot.IsDead)
            Function.Call((Hash)0xDAD029E187A2BEB4UL, pilot.Handle, u.V.Handle, 0, 0, pp.X, pp.Y, pp.Z + 28f, 4, 45f, 15f, -1f, 40, 25, -1f, 0);
        if (!u.Dropped && D2(u.V.Position, pp) < 90f)
        {
            u.Dropped = true; u.DropAt = now;
            foreach (Ped c in u.Crew) if (Ok(c) && !c.IsDead && (pilot == null || c != pilot)) Function.Call((Hash)0x09693B0312F91649UL, c.Handle, 0f);
            Sub("~b~Officers are rappelling in");
        }
        else if (u.Dropped && !u.Landed && now > u.DropAt.AddSeconds(9))
        {
            u.Landed = true;
            int grp = Function.Call<int>(Hash.GET_PLAYER_GROUP, Game.Player.Handle);
            foreach (Ped c in u.Crew)
            {
                if (!Ok(c) || c.IsDead || (pilot != null && c == pilot)) continue;
                if (c.IsInVehicle())
                {
                    float gz; Vector3 t = pp + new Vector3(Rf(-5f, 5f), Rf(-5f, 5f), 0f);
                    Gz(t.X, t.Y, pp.Z, out gz);
                    c.Position = new Vector3(t.X, t.Y, gz + 0.5f);
                }
                Function.Call(Hash.SET_PED_AS_GROUP_MEMBER, c.Handle, grp);
            }
        }
        if (u.Landed && EnemyNear) PShoot(u);
    }
    void PUnits()
    {
        Ped p = P; if (p.IsDead) return;
        DateTime now = DateTime.Now; Vector3 pp = p.Position;
        bool pv = p.IsInVehicle(); Vehicle pvh = pv ? p.CurrentVehicle : null;
        for (int i = Units.Count - 1; i >= 0; i--)
        {
            PUnit u = Units[i];
            bool any = false;
            foreach (Ped c in u.Crew) if (Ok(c) && !c.IsDead) { any = true; break; }
            if (!any) { PRelease(u, false); Units.RemoveAt(i); continue; }
            if (u.Kind != 2 && !u.Out && !Ok(u.V)) u.Out = true;
            float d = UDist(u, pp);
            if (d > (u.Kind == 2 ? 650f : 260f)) { PWarp(u); continue; }
            if (now < u.Next) continue;
            u.Next = now.AddSeconds(2.5);
            if (u.Kind == 2) { PHeli(u, pp, now); continue; }
            if (pv)
            {
                if (u.Out) PBoard(u);
                if (!u.Out && Ok(u.V))
                {
                    Ped drv = u.V.Driver;
                    if (drv != null && Ok(drv) && !drv.IsDead && (u.Mode != 1 || now > u.EscortRe))
                    {
                        Function.Call((Hash)0x0FA6E4B75F302400UL, drv.Handle, u.V.Handle, pvh.Handle, -1, 45f, 786603, 8f, 0, 15f);
                        u.Mode = 1; u.EscortRe = now.AddSeconds(10);
                    }
                    if (EnemyNear) PShoot(u);
                }
            }
            else if (!u.Out)
            {
                if (d > 30f)
                {
                    Ped drv = u.V.Driver;
                    if (drv != null && Ok(drv) && !drv.IsDead && (u.Mode != 0 || now > u.EscortRe))
                    {
                        Function.Call((Hash)0xE2A2AA2F659D77A7UL, drv.Handle, u.V.Handle, pp.X, pp.Y, pp.Z, 38f, 1, u.MHash, 786603, 12f, 1f);
                        u.Mode = 0; u.EscortRe = now.AddSeconds(4);
                    }
                }
                else PDismount(u);
            }
            else if (EnemyNear) PShoot(u);
        }
    }

    // ---------------- رسم الواجهة ----------------
    void PolDraw()
    {
        Vector3 pp = P.Position; DateTime now = DateTime.Now;
        string head = "POLICE MODE    ZONES " + Zones.Count + "    LIBERATED " + PolFreed + "    UNITS " + Units.Count;
        if (PolEnd != DateTime.MinValue) { int s = (int)Math.Max(0, (PolEnd - now).TotalSeconds); head += "    " + (s / 60).ToString("00") + ":" + (s % 60).ToString("00"); }
        Txt(head, 0.5f, 0.085f, 0.42f, 120, 190, 255);
        GZone best = null; float bd = 1e9f;
        foreach (GZone z in Zones)
        {
            float d = D2(pp, z.C); if (d < bd) { bd = d; best = z; }
            if (d < 900f)
            {
                float mz = z.ZOk ? z.C.Z : pp.Z;
                int r = z.Power >= 99f ? 255 : 255, g = z.Power >= 99f ? 30 : (z.Power >= 50f ? 130 : 210), b = z.Power >= 99f ? 30 : 30;
                Function.Call(Hash.DRAW_MARKER, 1, z.C.X, z.C.Y, mz - 1f, 0f, 0f, 0f, 0f, 0f, 0f, z.Rad * 2f, z.Rad * 2f, 80f, r, g, b, 55, false, false, 2, false, 0, 0, false);
            }
        }
        if (best != null)
            Txt("NEAREST: " + best.Owner + "   " + ((int)bd) + " m   GANG POWER " + ((int)best.Power) + "%" + (best.Ally != 0 ? "   (ALLIED)" : ""), 0.5f, 0.108f, 0.4f, 255, best.Power >= 99f ? 90 : 210, best.Power >= 99f ? 90 : 90);
        else Txt("ALL ZONES LIBERATED - new gangs are coming", 0.5f, 0.108f, 0.4f, 90, 255, 120);
        if (Coup && (Fr / 25) % 2 == 0) Txt("COUP IN PROGRESS - break the gang alliance!", 0.5f, 0.131f, 0.5f, 255, 40, 40);
        foreach (GZone z in Zones)
            if (z.Cap > 0f)
            {
                float w = 0.3f * Math.Min(100f, z.Cap) / 100f;
                Rect(0.5f, 0.915f, 0.3f, 0.02f, 0, 0, 0, 190);
                Rect(0.35f + w / 2f, 0.915f, w, 0.016f, 90, 255, 120, 230);
                Txt("LIBERATING " + z.Owner + "  " + ((int)z.Cap) + "%", 0.5f, 0.885f, 0.4f, 255, 255, 255);
                break;
            }
        Txt("UP police car   RIGHT SWAT   LEFT helicopter   DOWN waypoint to nearest zone", 0.5f, 0.965f, 0.3f, 210, 210, 210);
    }

    void PolTick()
    {
        if (MenuOn || PolOn)
        {
            int[] cs = { 27, 172, 173, 174, 175 };
            foreach (int cc in cs) Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, cc, true);
        }
        if (MenuOn) { Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 176, true); Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 177, true); }
        if (!PolOn) return;
        try
        {
            DateTime now = DateTime.Now;
            if (PolEnd != DateTime.MinValue && now >= PolEnd) { int f = PolFreed; PolStop(); Sub("~y~POLICE MODE: time is up. Zones liberated: " + f); return; }
            PolDraw();
            if (Fr % 30 == 0) PolZones();
            if (Fr % 30 == 15) PUnits();
        }
        catch (Exception ex) { PolErr("POLICE", ex); }
    }
}

// ================= أسمارو داون هيل (مدموج هون) =================
// OVERLYASMARO - باركور الطيحة. حطه بمجلد scripts جنب السكريبت الأساسي.
// الدخول والخروج من F6 بس | نقطة النومباد = ارجع لفوق | صفر النومباد (ضغط مطوّل) = تيربو خفيف
// لوغو (اختياري): scripts\asmaro_logo.png
public class AsmaroDownhill : Script
{
    // x,y,z,qx,qy,qz,qw
    static readonly float[] D = {
423.649f,-3538.71f,1415.86f,0f,0f,0.997857f,-0.0654386f,
252.849f,-2254.72f,4.91393f,0.00346423f,-0.0565868f,0.996526f,-0.0610071f,
253.843f,-2262.81f,4.12628f,0.00266538f,-0.0435378f,0.997181f,-0.0610472f,
254.837f,-2270.9f,3.41247f,0.00266538f,-0.0435378f,0.997181f,-0.0610472f,
254.837f,-2270.9f,3.41247f,0.00266538f,-0.0435378f,0.997181f,-0.0610472f,
255.79f,-2278.64f,2.93905f,0.00106643f,-0.0174197f,0.997979f,-0.0610961f,
256.754f,-2286.47f,2.87288f,-0.000266627f,0.0043552f,0.998122f,-0.0611048f,
257.705f,-2294.21f,3.42815f,-0.00346424f,0.0565869f,0.996526f,-0.0610071f,
258.717f,-2302.45f,4.65477f,-0.00534693f,0.0873399f,0.994303f,-0.060871f,
258.717f,-2302.45f,4.65477f,-0.00534693f,0.0873399f,0.994303f,-0.060871f,
259.821f,-2311.41f,6.53783f,-0.00722452f,0.11801f,0.991131f,-0.0606768f,
260.759f,-2319.06f,8.61288f,-0.008784f,0.143483f,0.987765f,-0.0604707f,
261.729f,-2326.96f,11.2659f,-0.0106476f,0.173924f,0.982861f,-0.0601706f,
262.755f,-2335.29f,14.5588f,-0.0121929f,0.199166f,0.978059f,-0.0598765f,
263.748f,-2343.35f,18.1624f,-0.0131163f,0.214249f,0.974866f,-0.0596811f,
264.736f,-2351.39f,22.1355f,-0.0146637f,0.239525f,0.968965f,-0.0593199f,
265.692f,-2359.16f,26.4917f,-0.0159439f,0.260438f,0.963555f,-0.0589886f,
266.556f,-2366.19f,30.8636f,-0.0175336f,0.286406f,0.956158f,-0.0585358f,
267.355f,-2372.69f,35.4209f,-0.0187964f,0.307031f,0.949736f,-0.0581434f,
268.206f,-2379.61f,40.7079f,-0.0200504f,0.327511f,0.942869f,-0.0577243f,
268.961f,-2385.74f,45.8574f,-0.021295f,0.347839f,0.935561f,-0.0572798f,
269.745f,-2392.1f,51.5863f,-0.0222223f,0.362978f,0.929789f,-0.0569797f,
270.488f,-2398.12f,57.3775f,-0.0231451f,0.378021f,0.923769f,-0.0566991f,
271.177f,-2403.72f,63.2114f,-0.0246788f,0.402869f,0.913164f,-0.0567293f,
271.859f,-2409.18f,69.5498f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
272.643f,-2415.01f,76.584f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
272.643f,-2415.01f,76.584f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
273.415f,-2420.74f,83.5107f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
274.15f,-2426.2f,90.1153f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
274.88f,-2431.62f,96.6662f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
275.592f,-2436.91f,103.056f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
276.322f,-2442.33f,109.607f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
277.075f,-2447.93f,116.372f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
277.823f,-2453.49f,123.084f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
278.606f,-2459.31f,130.119f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
399.018f,-3355.53f,1210.97f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
279.378f,-2465.04f,137.045f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
280.168f,-2470.9f,144.133f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
280.915f,-2476.46f,150.845f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
281.693f,-2482.23f,157.826f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
282.476f,-2488.05f,164.86f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
283.206f,-2493.48f,171.411f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
283.99f,-2499.3f,178.445f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
284.749f,-2504.94f,185.264f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
285.491f,-2510.45f,191.922f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
286.239f,-2516f,198.634f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
286.239f,-2516f,198.634f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
287.01f,-2521.74f,205.561f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
287.74f,-2527.16f,212.112f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
288.488f,-2532.71f,218.824f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
289.252f,-2538.38f,225.682f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
289.999f,-2543.94f,232.386f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
290.737f,-2549.44f,239.013f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
291.46f,-2554.82f,245.501f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
292.213f,-2560.43f,252.266f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
292.936f,-2565.81f,258.755f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
292.936f,-2565.81f,258.755f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
293.705f,-2571.54f,265.658f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
294.444f,-2577.03f,272.285f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
295.228f,-2582.87f,279.327f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
295.982f,-2588.48f,286.092f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
296.751f,-2594.21f,292.995f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
297.504f,-2599.82f,299.76f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
298.243f,-2605.31f,306.387f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
299.027f,-2611.15f,313.428f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
299.781f,-2616.77f,320.193f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
300.534f,-2622.38f,326.958f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
301.273f,-2627.87f,333.585f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
302.026f,-2633.48f,340.35f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
302.765f,-2638.98f,346.977f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
303.503f,-2644.47f,353.604f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
304.272f,-2650.2f,360.507f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
305.026f,-2655.81f,367.272f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
305.779f,-2661.42f,374.037f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
306.533f,-2667.03f,380.802f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
307.287f,-2672.64f,387.567f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
308.025f,-2678.14f,394.194f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
308.809f,-2683.98f,401.235f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
309.578f,-2689.7f,408.138f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
310.332f,-2695.31f,414.903f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
311.07f,-2700.81f,421.53f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
311.809f,-2706.31f,428.157f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
312.578f,-2712.03f,435.06f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
313.316f,-2717.53f,441.687f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
314.023f,-2722.79f,448.038f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
314.762f,-2728.29f,454.665f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
315.531f,-2734.02f,461.568f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
316.3f,-2739.74f,468.471f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
317.069f,-2745.47f,475.374f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
317.807f,-2750.96f,482.001f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
318.545f,-2756.46f,488.628f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
319.284f,-2761.95f,495.255f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
320.053f,-2767.68f,502.158f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
320.791f,-2773.17f,508.785f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
321.514f,-2778.56f,515.274f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
321.514f,-2778.56f,515.274f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
322.298f,-2784.4f,522.315f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
323.037f,-2789.89f,528.942f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
323.806f,-2795.62f,535.845f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
324.544f,-2801.11f,542.472f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
325.282f,-2806.61f,549.099f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
326.021f,-2812.11f,555.726f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
326.759f,-2817.6f,562.353f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
327.528f,-2823.33f,569.256f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
328.281f,-2828.94f,576.021f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
329.02f,-2834.43f,582.648f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
329.789f,-2840.16f,589.551f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
330.542f,-2845.77f,596.316f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
331.281f,-2851.27f,602.943f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
332.034f,-2856.88f,609.708f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
332.803f,-2862.6f,616.611f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
333.542f,-2868.1f,623.238f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
334.326f,-2873.94f,630.279f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
335.064f,-2879.43f,636.906f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
335.818f,-2885.04f,643.671f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
336.572f,-2890.65f,650.436f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
337.356f,-2896.49f,657.477f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
338.079f,-2901.88f,663.966f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
339.417f,-2911.84f,675.977f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
338.756f,-2906.91f,670.041f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
340.202f,-2917.68f,683.018f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
340.94f,-2923.17f,689.645f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
341.678f,-2928.67f,696.272f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
342.417f,-2934.16f,702.899f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
343.17f,-2939.78f,709.664f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
343.924f,-2945.39f,716.429f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
344.647f,-2950.77f,722.918f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
345.4f,-2956.38f,729.683f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
346.154f,-2961.99f,736.448f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
346.892f,-2967.48f,743.075f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
347.677f,-2973.32f,750.116f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
348.446f,-2979.05f,757.019f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
349.184f,-2984.55f,763.646f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
349.184f,-2984.55f,763.646f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
349.938f,-2990.16f,770.411f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
350.661f,-2995.54f,776.9f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
351.384f,-3000.92f,783.389f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
352.106f,-3006.3f,789.878f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
352.829f,-3011.68f,796.367f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
353.598f,-3017.41f,803.27f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
354.352f,-3023.02f,810.035f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
355.075f,-3028.4f,816.524f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
355.829f,-3034.01f,823.289f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
356.582f,-3039.62f,830.054f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
357.336f,-3045.23f,836.819f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
358.059f,-3050.61f,843.308f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
358.843f,-3056.45f,850.349f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
359.582f,-3061.95f,856.976f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
360.335f,-3067.56f,863.741f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
361.058f,-3072.94f,870.23f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
361.796f,-3078.44f,876.857f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
362.55f,-3084.05f,883.622f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
363.273f,-3089.43f,890.111f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
363.996f,-3094.81f,896.6f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
364.734f,-3100.31f,903.227f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
365.472f,-3105.8f,909.854f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
366.226f,-3111.41f,916.619f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
366.995f,-3117.14f,923.522f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
367.733f,-3122.63f,930.149f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
368.456f,-3128.02f,936.637f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
369.195f,-3133.51f,943.264f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
369.964f,-3139.24f,950.167f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
370.702f,-3144.73f,956.794f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
371.425f,-3150.12f,963.283f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
372.148f,-3155.5f,969.772f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
372.932f,-3161.34f,976.813f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
373.686f,-3166.95f,983.578f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
374.439f,-3172.56f,990.343f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
375.178f,-3178.05f,996.97f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
375.947f,-3183.78f,1003.87f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
376.67f,-3189.16f,1010.36f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
377.408f,-3194.66f,1016.99f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
378.131f,-3200.04f,1023.48f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
378.915f,-3205.88f,1030.52f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
379.684f,-3211.6f,1037.42f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
380.438f,-3217.21f,1044.19f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
381.222f,-3223.05f,1051.23f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
381.93f,-3228.32f,1057.58f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
382.668f,-3233.82f,1064.21f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
383.406f,-3239.31f,1070.83f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
384.129f,-3244.69f,1077.32f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
384.883f,-3250.3f,1084.09f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
385.606f,-3255.69f,1090.58f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
386.36f,-3261.3f,1097.34f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
387.144f,-3267.14f,1104.38f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
387.913f,-3272.86f,1111.29f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
388.682f,-3278.59f,1118.19f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
389.42f,-3284.08f,1124.82f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
390.143f,-3289.46f,1131.3f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
390.866f,-3294.85f,1137.79f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
391.589f,-3300.23f,1144.28f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
392.343f,-3305.84f,1151.05f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
393.096f,-3311.45f,1157.81f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
393.835f,-3316.94f,1164.44f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
394.573f,-3322.44f,1171.07f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
395.342f,-3328.17f,1177.97f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
396.126f,-3334.01f,1185.01f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
396.849f,-3339.39f,1191.5f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
253.311f,-2257.48f,5.05514f,0.0964622f,0.0132763f,0.0688238f,0.992866f,
252.184f,-2249.3f,6.86554f,0.123291f,0.0150166f,0.0608908f,0.990387f,
252.841f,-2254.65f,6.05232f,0.150045f,0.0164881f,0.0494115f,0.987306f,
252.166f,-2246.82f,8.49854f,0.150459f,0.012871f,0.0485029f,0.987342f,
251.363f,-2238.51f,11.3f,0.166467f,0.0135977f,0.0426889f,0.985029f,
251.363f,-2238.51f,11.3f,0.166467f,0.0135977f,0.0426889f,0.985029f,
250.336f,-2223.67f,17.211f,0.20366f,0.0147901f,0.0208735f,0.978707f,
250.736f,-2230.96f,14.1505f,0.193058f,0.0145414f,0.0287348f,0.980659f,
398.295f,-3350.15f,1204.48f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
399.812f,-3362.93f,1214.21f,0.00171264f,-0.0269951f,0.997628f,-0.0632921f,
400.951f,-3371.9f,1213.74f,0.00171264f,-0.0269951f,0.997628f,-0.0632921f,
401.178f,-3373.69f,1213.64f,0.00171264f,-0.0269951f,0.997628f,-0.0632921f,
397.588f,-3344.88f,1198.13f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
399.699f,-3360.58f,1217.07f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
400.479f,-3366.39f,1224.07f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
401.259f,-3372.19f,1231.06f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
401.974f,-3377.5f,1237.47f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
402.722f,-3383.06f,1244.18f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
403.502f,-3388.86f,1251.18f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
404.152f,-3393.7f,1257.01f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
404.932f,-3399.5f,1264f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
405.679f,-3405.06f,1270.71f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
406.427f,-3410.62f,1277.41f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
407.174f,-3416.18f,1284.12f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
407.89f,-3421.49f,1290.53f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
408.67f,-3427.29f,1297.52f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
409.417f,-3432.85f,1304.23f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
410.165f,-3438.41f,1310.93f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
410.945f,-3444.21f,1317.93f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
411.725f,-3450.01f,1324.93f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
412.472f,-3455.57f,1331.63f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
413.22f,-3461.13f,1338.34f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
413.935f,-3466.45f,1344.75f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
414.715f,-3472.25f,1351.74f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
415.495f,-3478.05f,1358.74f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
416.275f,-3483.85f,1365.74f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
416.99f,-3489.17f,1372.15f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
417.737f,-3494.73f,1378.85f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
418.517f,-3500.53f,1385.85f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
419.232f,-3505.85f,1392.26f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
419.947f,-3511.16f,1398.68f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
420.728f,-3516.96f,1405.67f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
421.475f,-3522.52f,1412.38f,-0.0259356f,0.422534f,0.904025f,-0.0594178f,
422.454f,-3529.95f,1415.85f,-0f,0f,0.997548f,-0.0699848f,
    };
    const int Model1 = -613845235;
    static readonly Vector3 Off = new Vector3(0f, -2500f, 600f); // مكان الماب (فوق البحر)
    const float CutLo = 300f, CutHi = 1180f;  // قصّ النزلة: كبّر CutLo أو صغّر CutHi لتطول

    // القفزة
    const float Vf = 70f, Vz = 30f, G = 9.8f;
    const float FanD = 110f, FanZ = 25f, FanX = 12f, FanLen = 22f;
    const float RingD = 214f, RingZ = 46f, RingIn = 9f, RingOut = 13f;
    const float FloorDrop = 20f, FinishD = 520f, FinishR = 10f;

    static readonly string[] Cars = { "adder", "zentorno", "t20", "osiris", "turismor", "nero", "sultanrs", "elegy2", "jester", "banshee", "comet2", "italigtb" };

    class It { public Vector3 P; public float X, Y, Z, W; public float Yaw; public int Hash; public bool Quat; }
    readonly List<It> Items = new List<It>();
    readonly List<Entity> Props = new List<Entity>();
    readonly List<Vehicle> Spawned = new List<Vehicle>();
    readonly Random R = new Random();
    Vector3 Start, L, F, Rt, Home, Fin;
    float Head, FloorZ, DL;
    bool On, Building, Flying, Armed = true, HomeSet;
    int BuildI, FlyT0, InT0 = -1, BannerUntil, RoundAt;
    string Banner = "", Sub2 = "";
    DateTime RoundStart = DateTime.Now;
    float PrevD;

    readonly string Save;
    readonly Dictionary<string, int> Cups = new Dictionary<string, int>();
    string Logo;

    public AsmaroDownhill()
    {
        Save = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "asmaro_pk7");
        try { Directory.CreateDirectory(Save); } catch { }
        try
        {
            string f = Path.Combine(Save, "cups.txt");
            if (File.Exists(f)) foreach (string line in File.ReadAllLines(f)) { string[] s = line.Split('='); int n; if (s.Length == 2 && int.TryParse(s[1], out n)) Cups[s[0]] = n; }
        }
        catch { }
        string lg = Path.Combine(BaseDirectory, "asmaro_logo.png");
        if (File.Exists(lg)) Logo = lg;
        Interval = 0;
        Tick += OnTick;
        KeyDown += OnKey;
        KeyDown += MoreKeys;
        LoadFlags();
        Inst = this;
        Init2();
        AppDomain.CurrentDomain.SetData("asmaro.dh.ready", true);
        KeyDown += TestKeys;
        Aborted += delegate { Clear(); try { Lst.Close(); } catch { } };
    }

    Ped P { get { return Game.Player.Character; } }
    Vector3 At(float d, float x, float z) { return L + F * d + Rt * x + new Vector3(0f, 0f, z); }

    int Menu, Sel; bool Sure; // 0 مسكر، 1 رئيسية، 2 أشخاص، 3 تأكيد التصفير
    readonly Dictionary<string, string> Names = new Dictionary<string, string>();
    bool FromF6;
    public static AsmaroDownhill Inst;
    public bool Active { get { return On || Building; } }
    public void Leave() { Menu = 0; Picking = null; Exit(); }
    public void SetFlag(string id, string cc)
    {
        if (string.IsNullOrEmpty(id) || Array.IndexOf(Cc, cc) < 0) return;
        Flags[id] = cc; SaveFlags();
    }
    void SaveFlags()
    {
        List<string> l = new List<string>();
        foreach (KeyValuePair<string, string> kv in Flags) l.Add(kv.Key + "=" + kv.Value);
        try { File.WriteAllLines(Path.Combine(Save, "flags.txt"), l.ToArray()); } catch { }
    }
    void OnKey(object s, KeyEventArgs e)
    {
        if (Menu == 0) return;
        if (e.KeyCode == Keys.F6 || e.KeyCode == Keys.Escape) { Menu = 0; Sure = false; return; }
        List<KeyValuePair<string, int>> list = Players();
        int count = Menu == 1 ? 3 : Menu == 2 ? list.Count : 2;
        if (e.KeyCode == Keys.Up && count > 0) { Sel = (Sel + count - 1) % count; Sure = false; }
        else if (e.KeyCode == Keys.Down && count > 0) { Sel = (Sel + 1) % count; Sure = false; }
        else if (e.KeyCode == Keys.Back)
        {
            if (Menu == 1) { Menu = 0; if (FromF6) AppDomain.CurrentDomain.SetData("asmaro.f6.open", true); }
            else { Menu = 1; Sel = 0; }
            Sure = false;
        }
        else if (Menu == 2 && e.KeyCode == Keys.Space && On && Sel < count)
        {
            Picking = list[Sel].Key; Menu = 0; Sure = false;
            string had; Pick = Flags.TryGetValue(Picking, out had) ? Math.Max(0, Array.IndexOf(Cc, had)) : 0;
        }
        else if (Menu == 2 && (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right) && Sel < count)
        {
            string id = list[Sel].Key;
            Cups[id] = Math.Max(0, list[Sel].Value + (e.KeyCode == Keys.Right ? 1 : -1));
            SaveCups(); Sure = false;
            Sel = Math.Max(0, Players().FindIndex(delegate(KeyValuePair<string, int> q) { return q.Key == id; }));
        }
        else if (e.KeyCode == Keys.Enter)
        {
            if (Menu == 1)
            {
                if (Sel == 0)
                {
                    Menu = 0;
                    if (On || Building) Exit();
                    else { if (FromF6) AppDomain.CurrentDomain.SetData("asmaro.dh.enter", true); Build(); }
                }
                else { Menu = Sel == 1 ? 2 : 3; Sel = 0; }
            }
            else if (Menu == 2 && Sel < count)
            {
                if (!Sure) { Sure = true; return; }
                Remove(list[Sel].Key); SaveCups(); Sure = false; Sel = 0;
            }
            else if (Menu == 3)
            {
                if (Sel == 1) { foreach (KeyValuePair<string, int> kv in list) Remove(kv.Key); Cups.Clear(); SaveCups(); WinId = null; }
                Menu = 1; Sel = 0;
            }
        }
    }
    // كل الأسماء بالقائمة، حتى اللي صار عندهم صفر (لتقدر ترجّع تزيدلهم)
    List<KeyValuePair<string, int>> Players()
    {
        List<KeyValuePair<string, int>> t = new List<KeyValuePair<string, int>>(Cups);
        t.RemoveAll(delegate(KeyValuePair<string, int> q) { return q.Key == "asmaro"; });
        t.Sort(delegate(KeyValuePair<string, int> a, KeyValuePair<string, int> b) { int c = b.Value.CompareTo(a.Value); return c != 0 ? c : string.CompareOrdinal(a.Key, b.Key); });
        return t;
    }
    void MenuSync()
    {
        AppDomain ad = AppDomain.CurrentDomain;
        object o = ad.GetData("asmaro.dh.open");
        if (o is bool && (bool)o) { ad.SetData("asmaro.dh.open", false); Menu = 1; Sel = 0; Sure = false; FromF6 = true; }
        ad.SetData("asmaro.dh.menu", Menu != 0);
    }
    List<KeyValuePair<string, int>> Top()
    {
        List<KeyValuePair<string, int>> t = new List<KeyValuePair<string, int>>(Cups);
        t.RemoveAll(delegate(KeyValuePair<string, int> q) { return q.Key == "asmaro" || q.Value <= 0; });
        t.Sort(delegate(KeyValuePair<string, int> a, KeyValuePair<string, int> b) { return b.Value.CompareTo(a.Value); });
        return t;
    }
    void Remove(string id)
    {
        Cups.Remove(id); if (WinId == id) WinId = null; if (Picking == id) Picking = null;
        try { foreach (string f in Directory.GetFiles(Save, "w_" + id + "_*.png")) File.Delete(f); } catch { }
    }
    void SaveCups()
    {
        try
        {
            List<string> lines = new List<string>();
            foreach (KeyValuePair<string, int> kv in Cups) lines.Add(kv.Key + "=" + kv.Value);
            File.WriteAllLines(Path.Combine(Save, "cups.txt"), lines.ToArray());
        }
        catch { }
    }
    string NameOf(string id) { string n; return Names.TryGetValue(id, out n) ? n : id == "asmaro" ? "ASMARO" : id; }
    // اللعبة ما بتكتب عربي، فمنرسم الكتابة صورة
    readonly Dictionary<string, string> TxtPng = new Dictionary<string, string>();
    void Label(string text, float cx, float cy, float hN)
    {
        try
        {
            string fn;
            if (!TxtPng.TryGetValue(text, out fn))
            {
                string hex;
                using (System.Security.Cryptography.MD5 md = System.Security.Cryptography.MD5.Create())
                    hex = BitConverter.ToString(md.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text))).Replace("-", "");
                fn = Path.Combine(Save, "m_" + hex + ".png");
                if (!File.Exists(fn))
                {
                    bool rtl = false; foreach (char ch in text) if (ch >= 0x0600 && ch <= 0x06FF) { rtl = true; break; }
                    using (Bitmap bm = new Bitmap(640, 64))
                    using (Graphics g = Graphics.FromImage(bm))
                    using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                    {
                        if (rtl) sf.FormatFlags |= StringFormatFlags.DirectionRightToLeft;
                        sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                        float size = 38f;
                        Font f = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel);
                        while (size > 16f && g.MeasureString(text, f).Width > 630f) { f.Dispose(); size -= 2f; f = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel); }
                        g.DrawString(text, f, Brushes.Black, new RectangleF(2, 2, 640, 64), sf);
                        g.DrawString(text, f, Brushes.White, new RectangleF(0, 0, 640, 64), sf);
                        f.Dispose();
                        bm.Save(fn, System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
                TxtPng[text] = fn;
            }
            Sprite(fn, cx, cy, hN, 10f);
        }
        catch { }
    }
    void DrawMenu()
    {
        Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
        object lg = AppDomain.CurrentDomain.GetData("asmaro.lang");
        bool ar = !(lg is int) || (int)lg == 1;
        List<KeyValuePair<string, int>> list = Players();
        List<string> items = new List<string>();
        if (Menu == 1)
        {
            items.Add(On || Building ? (ar ? "الخروج من الماب" : "EXIT MAP") : (ar ? "دخول الماب" : "GO TO MAP"));
            items.Add(ar ? "أسماء الـ VIP والكؤوس" : "VIP PLAYERS & CUPS");
            items.Add(ar ? "مسح الجميع" : "CLEAR ALL");
        }
        else if (Menu == 3) { items.Add(ar ? "لا، رجوع" : "NO, GO BACK"); items.Add(ar ? "نعم، امسح الجميع" : "YES, CLEAR ALL"); }
        else foreach (KeyValuePair<string, int> kv in list) items.Add(NameOf(kv.Key));
        if (Sel >= items.Count) Sel = Math.Max(0, items.Count - 1);
        int first = Math.Max(0, Sel - 7), shown = Math.Min(8, items.Count - first);
        float asp = Function.Call<float>(Hash.GET_ASPECT_RATIO, false);
        Rect(0.5f, 0.5f, 0.36f, 0.56f, 12, 4, 6, 235);
        Label(ar ? "أسمارو داون هيل" : "ASMARO DOWNHILL", 0.5f, 0.255f, 0.055f);
        if (Menu == 2 && items.Count == 0) Label(ar ? "ما في أسماء بعد" : "NO PLAYERS YET", 0.5f, 0.45f, 0.038f);
        for (int i = 0; i < shown; i++)
        {
            int k = first + i;
            float y = 0.31f + i * 0.05f, mid = y + 0.022f; bool on = k == Sel;
            if (on) Rect(0.5f, mid, 0.34f, 0.047f, 220, 20, 40, 230);
            if (Menu != 2) { Label(items[k], 0.5f, mid, 0.038f); continue; }
            string id = list[k].Key;
            string pic = UserCard(id) ?? Card(id);
            if (pic != null) Sprite(pic, 0.345f, mid, 0.046f, 0.8f);
            if (on && Sure) Label(ar ? "اكبس Enter كمان مرة للحذف" : "ENTER AGAIN TO DELETE", 0.47f, mid, 0.032f);
            else Label(items[k], 0.45f, mid, 0.034f);
            if (Cup != null) Sprite(Cup, 0.625f, mid, 0.036f, 1f);
            Text((on ? "<  " : "") + list[k].Value + (on ? "  >" : ""), 0.625f + 0.03f, y + 0.006f, 0.42f, 255, 215, 0);
        }
        if (Menu == 2)
        {
            Label(ar ? "السهم اليمين: زيادة كأس  |  السهم الشمال: تنقيص كأس" : "RIGHT: +1 cup  |  LEFT: -1 cup", 0.5f, 0.722f, 0.028f);
            Label(ar ? "Space: اختيار العلم  |  Enter مرتين: حذف  |  Backspace: رجوع" : "SPACE: flag  |  ENTER x2: delete  |  BACKSPACE", 0.5f, 0.755f, 0.028f);
        }
        else Label(ar ? "فوق وتحت: اختيار  |  Enter: تأكيد  |  Backspace: رجوع" : "UP / DOWN: select  |  ENTER  |  BACKSPACE: back", 0.5f, 0.74f, 0.028f);
    }

    void Build()
    {
        Home = P.Position; HomeSet = true;
        Items.Clear();
        lock (Q) Q.Clear();
        int n = D.Length / 7;
        // نقطتين على النزلة المستقيمة لنقصّ قطعة كاملة بدون فراغ
        int lo = -1, hi = -1, end = 0;
        for (int i = 0; i < n; i++)
        {
            float z = D[i * 7 + 2], qy = D[i * 7 + 4];
            if (Math.Abs(qy - 0.422534f) < 0.001f)
            {
                if (z >= CutLo && (lo < 0 || z < D[lo * 7 + 2])) lo = i;
                if (z <= CutHi && (hi < 0 || z > D[hi * 7 + 2])) hi = i;
            }
            if (D[i * 7 + 1] > D[end * 7 + 1]) end = i;
        }
        if (lo < 0 || hi < 0) { GTA.UI.Screen.ShowSubtitle("~r~Map data error"); return; }
        Vector3 a = V(lo), b = V(hi), cut = b - a;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = V(i);
            if (p.Z >= a.Z && p.Z < b.Z && p.Y < -2400f) continue;
            if (p.Z >= b.Z) p = p - cut;
            if (Items.Exists(o => o.P.DistanceTo(p + Off) < 0.05f)) continue;
            It it = new It(); it.P = p + Off; it.Hash = Model1; it.Quat = true;
            it.X = D[i * 7 + 3]; it.Y = D[i * 7 + 4]; it.Z = D[i * 7 + 5]; it.W = D[i * 7 + 6];
            Items.Add(it);
        }
        Start = V(0) - cut + Off;
        L = V(end) + Off;
        Vector3 dir = L - Start; dir.Z = 0f; dir.Normalize();
        F = dir; Rt = new Vector3(F.Y, -F.X, 0f);
        Head = (float)(Math.Atan2(-F.X, F.Y) * 180.0 / Math.PI);
        DL = Vector3.Dot(L - Start, F);
        MakePads();
        FloorZ = L.Z - FloorDrop;
        Fin = At(FinishD, 0f, -FloorDrop);

        // أرضية البداية والنهاية من نفس قطعة طريق النزلة، بنفس العرض والعلو
        Model tm = new Model(Model1);
        if (!tm.Request(5000)) { GTA.UI.Screen.ShowSubtitle("~r~Track model not found"); Items.Clear(); return; }
        Vector3 mn, mx; Dims(tm, out mn, out mx);
        LaneW = mx.X - mn.X; if (LaneW < 6f || LaneW > 60f) LaneW = 14f;
        Model flat = new Model(FlatName);
        if (!flat.Request(5000)) { GTA.UI.Screen.ShowSubtitle("~r~Floor model not found"); Items.Clear(); return; }
        Vector3 a1, b1; Dims(flat, out a1, out b1);
        float fx = b1.X - a1.X, fy = b1.Y - a1.Y;
        FlatLen = Math.Max(fx, fy); FlatW = Math.Min(fx, fy);
        FlatTurn = fx > fy ? 90f : 0f; FlatTop = b1.Z; FlatMid = (a1 + b1) * 0.5f;
        if (FlatW < 4f) { GTA.UI.Screen.ShowSubtitle("~r~Floor model too small"); Items.Clear(); return; }
        Floor.Clear();
        Square(Start - F * (Step * 0.5f), -1f, 100f, 50f);                 // مربّع البداية
        Square(At(400f, 0f, -FloorDrop), 1f, 155f, 50f);                   // أرض الهبوط بس
        Building = true; BuildI = 0;
        Entity me = P.IsInVehicle() ? (Entity)P.CurrentVehicle : (Entity)P;
        Vector3 sp = Spawn();
        Move(me, sp + new Vector3(0f, 0f, 1.5f));
        me.IsPositionFrozen = true;
    }

    Vector3 V(int i) { return new Vector3(D[i * 7], D[i * 7 + 1], D[i * 7 + 2]); }
    Vector3 Spawn() { return Start - F * 60f + new Vector3(0f, 0f, Surf); }

    float LaneW = 14f, Surf;
    const float Step = 8.7f; // المسافة بين قطعتين بالنزلة
    void Road(Vector3 p)
    {
        It it = new It(); it.P = p; it.Hash = Model1; it.Quat = true;
        it.X = D[3]; it.Y = D[4]; it.Z = D[5]; it.W = D[6];
        Items.Add(it);
    }
    const string FlatName = "stt_prop_track_straight_l";
    float FlatLen, FlatW, FlatTurn, FlatTop;
    Vector3 FlatMid;
    readonly List<Entity> Floor = new List<Entity>();
    // بلاط مسطّح حرف بحرف: بيبلّش من edge وبيمتد لقدام (1) أو لورا (-1)
    void Square(Vector3 edge, float dir, float length, float width)
    {
        int rows = (int)Math.Ceiling(length / FlatLen), cols = (int)Math.Ceiling(width / FlatW);
        double a = (Head + FlatTurn) * Math.PI / 180.0;
        float cs = (float)Math.Cos(a), sn = (float)Math.Sin(a);
        Vector3 mid = new Vector3(FlatMid.X * cs - FlatMid.Y * sn, FlatMid.X * sn + FlatMid.Y * cs, FlatTop);
        for (int k = 0; k < rows; k++)
            for (int j = 0; j < cols; j++)
            {
                It it = new It(); it.Hash = new Model(FlatName).Hash; it.Yaw = Head + FlatTurn;
                it.P = edge + F * (dir * (k + 0.5f) * FlatLen) + Rt * ((j - (cols - 1) / 2f) * FlatW) - mid;
                Items.Add(it);
            }
    }
    void Dims(Model m, out Vector3 mn, out Vector3 mx)
    {
        OutputArgument a = new OutputArgument(), b = new OutputArgument();
        Function.Call((Hash)0x03E8D3D5F549087AUL, m.Hash, a, b);
        mn = a.GetResult<Vector3>(); mx = b.GetResult<Vector3>();
    }
    // علو سطح الطريق الحقيقي (شعاع على المجسمات)
    void Measure()
    {
        float lane = TopZ(Start + F * Step), flatZ = TopZ(Start - F * 30f);
        Surf = lane - Start.Z;
        foreach (Entity e in Floor)
        {
            if (!e.Exists()) continue;
            Vector3 p = e.Position + new Vector3(0f, 0f, lane - flatZ);
            Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, e.Handle, p.X, p.Y, p.Z, false, false, false);
        }
        FloorZ = L.Z - FloorDrop + Surf;
        Fin = At(FinishD, 0f, -FloorDrop + Surf);
    }
    float TopZ(Vector3 q)
    {
        Vector3 hit;
        return Ray(q + new Vector3(0f, 0f, 8f), q - new Vector3(0f, 0f, 10f), P, out hit) ? hit.Z : q.Z;
    }

    void BuildStep()
    {
        Model m1 = new Model(Model1);
        if (!m1.IsLoaded) { m1.Request(1000); return; }
        for (int k = 0; k < 12 && BuildI < Items.Count; k++, BuildI++)
        {
            It it = Items[BuildI];
            if (!it.Quat && !new Model(it.Hash).IsLoaded) { new Model(it.Hash).Request(1000); return; }
            int h = Function.Call<int>((Hash)0x9A294B2138ABB884UL, it.Hash, it.P.X, it.P.Y, it.P.Z, false, false, false);
            if (h == 0) continue;
            Entity e = Entity.FromHandle(h);
            if (e == null) continue;
            if (it.Quat) Function.Call((Hash)0x77B21BE7AC540F07UL, h, it.X, it.Y, it.Z, it.W);
            else e.Heading = it.Yaw;
            e.IsPositionFrozen = true;
            Function.Call((Hash)0x5927F96A78577363UL, h, 3000);
            Props.Add(e);
            if (!it.Quat) Floor.Add(e);
        }
        GTA.UI.Screen.ShowSubtitle("~y~Building ASMARO map " + (BuildI * 100 / Math.Max(1, Items.Count)) + "%", 200);
        if (BuildI < Items.Count) return;
        Building = false; On = true;
        ToTop();
        Surf = 0f; Measured = 0;
    }

    void SpawnCars()
    {
        foreach (Vehicle v in Spawned) if (v != null && v.Exists() && v != P.CurrentVehicle) v.Delete();
        Spawned.Clear();
        for (int i = 0; i < Cars.Length; i++)
        {
            Model m = new Model(Cars[i]);
            if (!m.IsValid || !m.Request(2000)) continue;
            float side = i % 2 == 0 ? -LaneW : LaneW;
            Vector3 p = Start - F * (66f - (i / 2) * 9f) + Rt * side + new Vector3(0f, 0f, Surf + 0.8f);
            Vehicle v = World.CreateVehicle(m, p, Head + (side < 0 ? -90f : 90f));
            if (v == null) continue;
            Tune(v); v.IsInvincible = true; Spawned.Add(v);
            m.MarkAsNoLongerNeeded();
        }
    }

    void Tune(Vehicle v)
    {
        int h = v.Handle;
        Function.Call(Hash.SET_VEHICLE_MOD_KIT, h, 0);
        for (int m = 0; m <= 16; m++)
        {
            int c = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, h, m);
            if (c > 0) Function.Call(Hash.SET_VEHICLE_MOD, h, m, c - 1, false);
        }
        Function.Call(Hash.TOGGLE_VEHICLE_MOD, h, 18, true);
        v.Mods.CustomPrimaryColor = Color.FromArgb(R.Next(256), R.Next(80), R.Next(256));
        v.Mods.CustomSecondaryColor = Color.Black;
        Function.Call(Hash.SET_VEHICLE_NUMBER_PLATE_TEXT, h, "ASMARO");
    }

    void Move(Entity e, Vector3 p)
    {
        Function.Call(Hash.REQUEST_COLLISION_AT_COORD, p.X, p.Y, p.Z);
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, e.Handle, p.X, p.Y, p.Z, false, false, false);
        e.Heading = Head; e.Velocity = Vector3.Zero;
    }

    void ToTop()
    {
        Ped p = P;
        Vehicle old = p.IsInVehicle() ? p.CurrentVehicle : null;
        if (old != null) old.IsPositionFrozen = false;
        p.Task.ClearAllImmediately();
        p.IsPositionFrozen = false;
        Move(p, Spawn() + new Vector3(0f, 0f, 1.5f));
        if (old != null) old.Delete();
        Driver = null; DriverName = null; OwnedCar = null; // السيارة راحت = ما إلها صاحب
        SpawnCars();
        p.IsInvincible = true;
        Function.Call(Hash.GIVE_WEAPON_TO_PED, p.Handle, 0xFBAB5776u, 1, false, false);
        MinesDirty = true; HasLast = false; FlipE = null; OilEnd = 0; Locked = false; Stage = 0; BreakQ = 0; ClearWheel(); SpinEnd = 0;
        Flying = false; Armed = true; InT0 = -1; RoundStart = DateTime.Now;
        Show("OVERLYASMARO", "Pick your car and GO!", 4000);
    }

    void Clear()
    {
        try
        {
            foreach (Entity e in Props) if (e != null && e.Exists()) e.Delete();
            foreach (Vehicle v in Spawned) if (v != null && v.Exists()) v.Delete();
            if (On || Building) { P.IsPositionFrozen = false; P.IsInvincible = false; }
        }
        catch { }
        Clear2();
        Props.Clear(); Spawned.Clear(); On = false; Building = false; Flying = false;
    }

    void Exit()
    {
        if (!On && !Building) return;
        Vehicle v = P.IsInVehicle() ? P.CurrentVehicle : null;
        Clear();
        P.Task.ClearAllImmediately();
        if (v != null && v.Exists()) v.Delete();
        if (HomeSet) Move(P, Home);
    }

    void Show(string a, string b, int ms) { Banner = a; Sub2 = b; BannerUntil = Game.GameTime + ms; }

    void OnTick(object s, EventArgs ev)
    {
        MenuSync();
        if (Menu != 0) DrawMenu();
        if (Building) { BuildStep(); return; }
        if (!On) return;
        if (P.IsDead) { Clear(); return; }
        Entity me = P.IsInVehicle() ? (Entity)P.CurrentVehicle : (Entity)P;
        Vector3 pos = me.Position;
        float d = Vector3.Dot(pos - L, F), x = Vector3.Dot(pos - L, Rt), z = pos.Z - L.Z;
        int now = Game.GameTime;

        if (pos.Z < FloorZ - 80f) { ToTop(); return; }

        // آخر النزلة: دفشة قوية
        if (Armed && P.IsInVehicle() && d > -8f && d < 6f && Math.Abs(x) < 20f && Math.Abs(z) < 12f)
        {
            Armed = false; Flying = true; FlyT0 = now; PrevD = d;
            Show("JUMP!", "", 1200);
        }
        if (Flying)
        {
            float t = (now - FlyT0) / 1000f;
            bool hit = t > 0.6f && Function.Call<bool>((Hash)0x8BAD02F0368D9E14UL, me.Handle);
            if (!P.IsInVehicle() || hit || pos.Z < FloorZ + 2.5f || t > 8f)
            {
                Flying = false;
                // هبوط: خفّف السرعة حتى تقدر توقف عالدايرة
                if (P.IsInVehicle() && d > 400f && pos.Z < FloorZ + 4f) me.Velocity = F * 18f;
            }
            else
            {
                // الأمام والارتفاع مضبوطين، يمين وشمال متل ما دخلت
                float side = Vector3.Dot(me.Velocity, Rt);
                // بتوجّه يمين وشمال بالهوا لتمرق بين الشفرات
                side += Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 59) * 0.5f;
                side = Math.Max(-12f, Math.Min(12f, side));
                me.Velocity = F * Vf + Rt * side + new Vector3(0f, 0f, Vz - G * t);
                PrevD = d;
            }
        }

        if (!Locked && Vector3.Dot(pos - (Start - F * 5f), F) > 0f) Locked = true;
        Vehicle cur = P.IsInVehicle() ? P.CurrentVehicle : null;
        if (cur != null && cur.IsInvincible && now >= ShieldEnd && Stage < Parts) cur.IsInvincible = false;
        Extra(now);
        DrawFinish(now);
        Finish(pos, now);
        Hud(now);
    }

    void Tri(Vector3 a, Vector3 b, Vector3 c, int r, int g, int bl)
    {
        Function.Call((Hash)0xAC26716048436851UL, a.X, a.Y, a.Z, b.X, b.Y, b.Z, c.X, c.Y, c.Z, r, g, bl, 255);
        Function.Call((Hash)0xAC26716048436851UL, c.X, c.Y, c.Z, b.X, b.Y, b.Z, a.X, a.Y, a.Z, r, g, bl, 255);
    }
    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 e, int r, int g, int bl) { Tri(a, b, c, r, g, bl); Tri(a, c, e, r, g, bl); }

    void Marker(int type, Vector3 p, float sx, float sz, int r, int g, int b, int a)
    {
        Function.Call((Hash)0x28477EC23D892089UL, type, p.X, p.Y, p.Z, 0f, 0f, 0f, 0f, 0f, 0f, sx, sx, sz, r, g, b, a, false, false, 2, false, 0, 0, false);
    }

    void DrawFinish(int now)
    {
        Vector3 up = new Vector3(0f, 0f, 0.15f);
        Vector3 a = Fin - F * FinishR - Rt * FinishR + up, b = Fin - F * FinishR + Rt * FinishR + up;
        Vector3 c = Fin + F * FinishR + Rt * FinishR + up, e = Fin + F * FinishR - Rt * FinishR + up;
        Vector3[] q = { a, b, c, e };
        for (int i = 0; i < 4; i++)
        {
            Vector3 m = q[i], n = q[(i + 1) % 4], inM = m + (Fin + up - m) * 0.08f, inN = n + (Fin + up - n) * 0.08f;
            Quad(m, n, inN, inM, 230, 20, 30);
        }
    }

    void Finish(Vector3 pos, int now)
    {
        Vector3 rel = pos - Fin;
        if (TowT0 < 0 && Math.Abs(Vector3.Dot(rel, F)) < FinishR && Math.Abs(Vector3.Dot(rel, Rt)) < FinishR && Math.Abs(rel.Z) < 5f) Win();
    }

    // آخر كادر وصل من السكريبت الأساسي بهالجولة = صاحب الكاس
    void Win()
    {
        string who = null, sender = DriverName;
        try
        {
            // الوناية بس لصاحب السيارة (اللي بعتها)
            if (!string.IsNullOrEmpty(Driver) && OwnedCar != null && (!P.IsInVehicle() || InOwnedCar()))
            {
                who = Driver;
                int cc; Cups.TryGetValue(who, out cc);
                if (UserCard(who) != null) File.Copy(UserCard(who), CardFile(who, cc + 1), true);
            }
        }
        catch { }
        if (who == null) who = "asmaro";
        int k; Cups.TryGetValue(who, out k); Cups[who] = k + 1;
        try
        {
            List<string> lines = new List<string>();
            foreach (KeyValuePair<string, int> kv in Cups) lines.Add(kv.Key + "=" + kv.Value);
            File.WriteAllLines(Path.Combine(Save, "cups.txt"), lines.ToArray());
        }
        catch { }
        ToTop();
        string name = who == "asmaro" || string.IsNullOrEmpty(sender) ? "ASMARO" : sender;
        if (NameOf(who) != who) name = NameOf(who);
        MakeName(name);
        Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "RACE_PLACED", "HUD_AWARDS", true);
        try { File.AppendAllText(Path.Combine(Save, "winners.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "  " + name + Environment.NewLine); } catch { }
        WinId = who; WinT = Game.GameTime;
        if (who != "asmaro" && !Flags.ContainsKey(who)) Picking = who;
    }

    string CardFile(string id, int n) { return Path.Combine(Save, "w_" + id + "_" + n + ".png"); }

    void Rect(float x, float y, float w, float h, int r, int g, int b, int a) { Function.Call(Hash.DRAW_RECT, x, y, w, h, r, g, b, a); }

    void Text(string s, float x, float y, float sc, int r, int g, int b)
    {
        Function.Call((Hash)0x66E0276CC5F6B9DAUL, 4);
        Function.Call((Hash)0x07C837F9A01C34C9UL, sc, sc);
        Function.Call((Hash)0xBE6B23FFA53FB442UL, r, g, b, 255);
        Function.Call((Hash)0xC02F4DBFB51D988BUL, true);
        Function.Call((Hash)0x2513DFB0FB8400FEUL);
        Function.Call((Hash)0x25FBB336DF1804CBUL, "STRING");
        Function.Call((Hash)0x6C188BE134E074AAUL, s);
        Function.Call((Hash)0xCD015E5BB0D96A57UL, x, y);
    }

    void Hud(int now)
    {
        if (now < BannerUntil)
        {
            Rect(0.5f, 0.185f, 0.42f, 0.13f, 12, 4, 6, 190);
            Rect(0.5f, 0.12f, 0.42f, 0.006f, 220, 20, 40, 255);
            Rect(0.5f, 0.25f, 0.42f, 0.006f, 220, 20, 40, 255);
            Text(Banner, 0.5f, 0.125f, 1.1f, 255, 255, 255);
            Text(Sub2, 0.5f, 0.2f, 0.55f, 255, 215, 0);
        }
        Board(now);
        if (now < VipEnd && VipFile != null) Sprite(VipFile, 0.5f, 0.45f, 0.55f, 500f / 640f);
    }

    // ---------------- توب 5 + الأعلام + الكؤوس ----------------
    static readonly string[] Cc = { "lb", "sy", "jo", "ps", "iq", "sa", "ae", "kw", "qa", "bh", "om", "ye", "eg", "sd", "ly", "tn", "dz", "ma", "mr", "so", "dj", "km" };
    static readonly string[] CcName = { "LEBANON", "SYRIA", "JORDAN", "PALESTINE", "IRAQ", "SAUDI ARABIA", "UAE", "KUWAIT", "QATAR", "BAHRAIN", "OMAN", "YEMEN", "EGYPT", "SUDAN", "LIBYA", "TUNISIA", "ALGERIA", "MOROCCO", "MAURITANIA", "SOMALIA", "DJIBOUTI", "COMOROS" };
    readonly Dictionary<string, string> Flags = new Dictionary<string, string>();
    string Picking, WinId, Cup, Owner; int Pick, WinT, OwnerAt;

    void LoadFlags()
    {
        try
        {
            string f = Path.Combine(Save, "flags.txt");
            if (File.Exists(f)) foreach (string l in File.ReadAllLines(f)) { string[] q = l.Split('='); if (q.Length == 2) Flags[q[0]] = q[1]; }
            string nf = Path.Combine(Save, "names.txt");
            if (File.Exists(nf)) foreach (string l in File.ReadAllLines(nf)) { string[] q = l.Split(new char[] { '=' }, 2); if (q.Length == 2) Names[q[0]] = q[1]; }
            // كأس ذهبي مرسوم
            Cup = Path.Combine(Save, "cup.png");
            using (Bitmap b = new Bitmap(100, 100))
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(Color.FromArgb(214, 160, 30), 7f))
                using (System.Drawing.Drawing2D.LinearGradientBrush gold = new System.Drawing.Drawing2D.LinearGradientBrush(new Point(20, 0), new Point(82, 0), Color.FromArgb(255, 236, 140), Color.FromArgb(184, 126, 10)))
                {
                    g.DrawEllipse(pen, 8, 14, 30, 30); g.DrawEllipse(pen, 62, 14, 30, 30);
                    g.FillPie(gold, 22, -38, 56, 104, 0, 180);
                    g.FillRectangle(gold, 44, 62, 12, 20);
                    g.FillRectangle(gold, 28, 80, 44, 14);
                }
                b.Save(Cup, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        catch { }
        System.Threading.ThreadPool.QueueUserWorkItem(delegate
        {
            System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;
            foreach (string c in Cc)
            {
                try
                {
                    if (File.Exists(FlagFile(c))) continue;
                    using (System.Net.WebClient w = new System.Net.WebClient()) File.WriteAllBytes(FlagFile(c), w.DownloadData("https://flagcdn.com/w320/" + c + ".png"));
                }
                catch { }
            }
        });
    }
    string FlagFile(string c) { return Path.Combine(Save, "flag_" + c + ".png"); }

    void MoreKeys(object o, KeyEventArgs e)
    {
        if (!On) return;
        if (Picking != null)
        {
            if (Menu != 0) return;
            if (e.KeyCode == Keys.Down) Pick = (Pick + 8) % Cc.Length;
            else if (e.KeyCode == Keys.Up) Pick = (Pick + Cc.Length - 8) % Cc.Length;
            else if (e.KeyCode == Keys.Right) Pick = (Pick + 1) % Cc.Length;
            else if (e.KeyCode == Keys.Left) Pick = (Pick + Cc.Length - 1) % Cc.Length;
            else if (e.KeyCode == Keys.Enter)
            {
                Flags[Picking] = Cc[Pick]; Picking = null; WinT = Game.GameTime - 2000;
                SaveFlags();
            }
        }
        // B = تيربو
        if (e.KeyCode == Keys.B && !Flying && P.IsInVehicle())
        {
            TurboEnd = Game.GameTime + 2500;
            Function.Call((Hash)0x2206BF9A37B7F724UL, "RaceTurbo", 0, false);
        }
    }

    string Card(string id)
    {
        int n; Cups.TryGetValue(id, out n);
        for (; n > 0; n--) if (File.Exists(CardFile(id, n))) return CardFile(id, n);
        return null;
    }

    void Board(int now)
    {
        // صورة صاحب السيارة فوق سيارته (مش صاحب آخر هدية)
        if (now - OwnerAt > 1000)
        {
            OwnerAt = now;
            Owner = !string.IsNullOrEmpty(Driver) ? UserCard(Driver) : null;
        }
        if (Owner != null && InOwnedCar())
        {
            Vector3 c = P.CurrentVehicle.Position + new Vector3(0f, 0f, 2.2f);
            OutputArgument ox = new OutputArgument(), oy = new OutputArgument();
            if (Function.Call<bool>((Hash)0x34E82F05DF2974F5UL, c.X, c.Y, c.Z, ox, oy)) Sprite(Owner, ox.GetResult<float>(), oy.GetResult<float>() - 0.07f, 0.14f, 0.8f);
        }

        List<KeyValuePair<string, int>> top = Top();
        for (int i = 0; i < top.Count && i < 5; i++)
        {
            string id = top[i].Key; int n = top[i].Value;
            float y = 0.19f + i * 0.128f;
            Rect(0.085f, y, 0.16f, 0.122f, 12, 4, 6, 180);
            Rect(0.007f, y, 0.004f, 0.122f, 220, 20, 40, 255);
            string card = Card(id);
            if (card != null) Sprite(card, 0.037f, y, 0.118f, 0.8f);
            string cc;
            if (Flags.TryGetValue(id, out cc) && File.Exists(FlagFile(cc))) { Sprite(FlagFile(cc), 0.095f, y - 0.026f, 0.042f, 1.6f); Text(CcName[Math.Max(0, Array.IndexOf(Cc, cc))], 0.138f, y - 0.014f, 0.26f, 255, 255, 255); }
            for (int k = 0; k < n && k < 5; k++) Sprite(Cup, 0.079f + k * 0.017f, y + 0.028f, 0.04f, 1f);
            if (n > 5) Text("x" + n, 0.15f, y - 0.045f, 0.45f, 255, 215, 0);
        }

        if (WinId != null) Celebrate(now, top);

        if (Picking != null)
        {
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            Rect(0.5f, 0.78f, 0.6f, 0.34f, 12, 4, 6, 230);
            for (int i = 0; i < Cc.Length; i++)
            {
                float x = 0.255f + (i % 8) * 0.07f, y = 0.67f + (i / 8) * 0.09f;
                Rect(x, y, 0.064f, 0.082f, i == Pick ? 255 : 60, i == Pick ? 205 : 40, i == Pick ? 30 : 45, 255);
                if (File.Exists(FlagFile(Cc[i]))) Sprite(FlagFile(Cc[i]), x, y, 0.065f, 1.5f);
            }
            Text(CcName[Pick] + "   -   ENTER", 0.5f, 0.905f, 0.5f, 255, 215, 0);
        }
    }

    string NameFile;
    void MakeName(string name)
    {
        try
        {
            NameFile = Path.Combine(Save, "name_" + DateTime.Now.Ticks + ".png");
            using (Bitmap b = new Bitmap(900, 180))
            using (Graphics g = Graphics.FromImage(b))
            using (System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath())
            using (System.Drawing.Drawing2D.LinearGradientBrush gold = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 20, 900, 140), Color.FromArgb(255, 246, 170), Color.FromArgb(200, 135, 5), 90f))
            using (Pen edge = new Pen(Color.FromArgb(70, 35, 0), 8f))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                StringFormat mid = new StringFormat(); mid.Alignment = StringAlignment.Center; mid.LineAlignment = StringAlignment.Center;
                float size = name.Length > 14 ? 70f : 110f;
                path.AddString(name, new FontFamily("Arial"), (int)FontStyle.Bold, size, new RectangleF(0, 0, 900, 180), mid);
                edge.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                g.DrawPath(edge, path); g.FillPath(gold, path);
                b.Save(NameFile, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        catch { NameFile = null; }
    }

    // ذهبي بالنص، وبعدين بيطير لمطرحه بالتوب
    void Celebrate(int now, List<KeyValuePair<string, int>> top)
    {
        if (Picking == WinId) WinT = now - 1000;
        float t = (now - WinT) / 1000f;
        if (t > 4.5f) { WinId = null; return; }
        float k = Ease(t - 3f);
        int alpha = (int)((1f - k) * (70f + 30f * (float)Math.Sin(now / 150f)));
        Rect(0.5f, 0.5f, 1f, 1f, 255, 185, 20, alpha);
        for (int i = 0; i < 70; i++) // ورق ذهبي نازل
        {
            float x = (i * 0.137f) % 1f, y = (i * 0.291f + t * (0.2f + (i % 5) * 0.05f)) % 1f;
            Rect(x, y, 0.004f, 0.014f, 255, i % 3 == 0 ? 245 : 200, i % 3 == 0 ? 180 : 30, (int)(255 * (1f - k)));
        }
        int rank = 0;
        while (rank < top.Count && rank < 5 && top[rank].Key != WinId) rank++;
        float ty = 0.19f + Math.Min(rank, 5) * 0.128f;
        string card = Card(WinId);
        if (card != null) Sprite(card, 0.5f + (0.037f - 0.5f) * k, 0.45f + (ty - 0.45f) * k, 0.42f - 0.3f * k, 0.8f);
        if (NameFile != null && Picking == null) Sprite(NameFile, 0.5f + (0.11f - 0.5f) * k, 0.14f + (ty - 0.14f) * k, 0.2f - 0.15f * k, 5f);
        string cc;
        if (Picking == null && Flags.TryGetValue(WinId, out cc) && File.Exists(FlagFile(cc)))
        {
            Sprite(FlagFile(cc), 0.5f + (0.095f - 0.5f) * k, 0.75f + (ty - 0.75f) * k, 0.11f - 0.07f * k, 1.6f);
            if (k < 0.1f) Text(CcName[Math.Max(0, Array.IndexOf(Cc, cc))], 0.5f, 0.82f, 1f, 255, 215, 0);
        }
    }

    // رسم صورة (بنفس طريقة السكريبت الأساسي)
    readonly Dictionary<string, object> Spr = new Dictionary<string, object>();
    void Sprite(string file, float cx, float cy, float hN, float ratio)
    {
        try
        {
            Type t = typeof(Script).Assembly.GetType("GTA.UI.CustomSprite");
            if (t == null) return;
            object s;
            if (!Spr.TryGetValue(file, out s))
            {
                s = t.GetConstructor(new Type[] { typeof(string), typeof(SizeF), typeof(PointF) }).Invoke(new object[] { file, new SizeF(10f, 10f), new PointF(0f, 0f) });
                Spr[file] = s;
            }
            float w0 = 720f * Function.Call<float>(Hash.GET_ASPECT_RATIO, false), h0 = 720f;
            float hh = h0 * hN, ww = hh * ratio;
            t.GetProperty("Position").SetValue(s, new PointF(cx * w0 - ww / 2f, cy * h0 - hh / 2f), null);
            t.GetProperty("Size").SetValue(s, new SizeF(ww, hh), null);
            MethodInfo m = t.GetMethod("ScaledDraw", Type.EmptyTypes);
            if (m == null) m = t.GetMethod("Draw", Type.EmptyTypes);
            m.Invoke(s, null);
        }
        catch { }
    }

    // ================= هدايا الماب (منفذ 8768) =================
    System.Net.HttpListener Lst;
    readonly Queue<string[]> Q = new Queue<string[]>();
    string Driver, DriverName; Vehicle OwnedCar;
    // صاحب السيارة بيضل صاحبها طول ما هي نفس السيارة
    bool InOwnedCar() { return OwnedCar != null && P.IsInVehicle() && P.CurrentVehicle.Handle == OwnedCar.Handle; }
    public void MenuCar()
    {
        if (!On) return;
        ToTop();
        Model m = new Model(Cars[R.Next(Cars.Length)]);
        if (!m.IsValid || !m.Request(2000)) return;
        Vehicle v = World.CreateVehicle(m, Spawn() + new Vector3(0f, 0f, 0.8f), Head);
        m.MarkAsNoLongerNeeded();
        if (v == null) return;
        Tune(v); Spawned.Add(v); P.SetIntoVehicle(v, VehicleSeat.Driver);
    }
    int SpinEnd, SpinNext, ShieldEnd, TurboEnd, TowT0 = -1, BreakEnd, LastFx;
    Vehicle Prev; Camera Cam;
    class Tmp { public Entity E; public int End; public Vector3 V; public bool Chase, Done; public Vector3 Dir; public bool Bumped, Rock; }
    readonly List<Tmp> Temps = new List<Tmp>();
    readonly List<Entity> Deco = new List<Entity>();
    readonly List<Entity> Broken = new List<Entity>();
    readonly List<Vector3> BrokenPos = new List<Vector3>();
    bool Decorated;

    static readonly string[] Wheel = {
        "adder","zentorno","t20","osiris","turismor","nero","nero2","italigtb","italigtb2","tempesta","reaper","fmj","pfister811","entityxf","vacca","bullet","cheetah","infernus","voltic","prototipo","xa21","vagner","visione","autarch","sc1","tezeract","tyrant","emerus","krieger","thrax",
        "banshee2","sultanrs","elegy2","jester","comet2","feltzer2","ninef","rapidgt","massacro","carbonizzare","coquette","dominator","gauntlet","buffalo2","ruiner","phoenix","vigero","sabregt","blade","hotknife",
        "tornado6","voodoo2","emperor2","ratloader","rebel","bfinjection","dune","surfer2","journey","peyote","manana","regina",
        "phantom","hauler","packer","mixer","rubble","tiptruck","dump","mule","benson","pounder","towtruck","tractor2","bus","ambulance","firetruk","trash","stockade",
        "bati","akuma","hakuchou","sanchez","faggio","faggio2","bagger","daemon","hexer","sovereign","bmx","shotaro","deathbike",
        "vigilante","deluxo","oppressor","oppressor2","scramjet","toreador","stromberg","ruiner2","monster","marshall","insurgent","technical","kuruma2","zr380","cerberus","blazer" };

    void Init2()
    {
        try
        {
            Directory.CreateDirectory(CardDir);
            Lst = new System.Net.HttpListener(); Lst.Prefixes.Add("http://localhost:8768/"); Lst.Start();
            System.Threading.Thread th = new System.Threading.Thread(delegate()
            {
                while (true)
                {
                    try { Handle(Lst.GetContext()); }
                    catch { if (Lst == null || !Lst.IsListening) break; }
                }
            });
            th.IsBackground = true; th.Start();
        }
        catch { }
    }

    string CardDir { get { return Path.Combine(Path.GetTempPath(), "asmaro_gta"); } }
    static string Safe(string v) { return System.Text.RegularExpressions.Regex.Replace(v ?? "", "[^A-Za-z0-9]", ""); }

    void Handle(System.Net.HttpListenerContext c)
    {
        System.Collections.Specialized.NameValueCollection q = c.Request.QueryString;
        System.Net.HttpListenerResponse rs = c.Response;
        rs.AddHeader("Access-Control-Allow-Origin", "*");
        rs.AddHeader("Access-Control-Allow-Private-Network", "true");
        rs.AddHeader("Access-Control-Allow-Headers", "*");
        try
        {
            string p = c.Request.Url.AbsolutePath, id = Safe(q["id"]);
            if (c.Request.HttpMethod == "OPTIONS") rs.StatusCode = 204;
            else if (p == "/card" || p == "/avatar")
            {
                string b64 = new StreamReader(c.Request.InputStream).ReadToEnd();
                byte[] png = Convert.FromBase64String(b64.Substring(b64.IndexOf(',') + 1));
                string file = Path.Combine(CardDir, p == "/card" ? "c_" + id + "_" + DateTime.Now.Ticks + ".png" : id + ".png");
                File.WriteAllBytes(file, png);
                if (p == "/card" && !string.IsNullOrEmpty(q["av"])) AddPhoto(file, q["av"]);
            }
            else if (p == "/state" || p == "/av")
            {
                byte[] o = p == "/state" ? System.Text.Encoding.UTF8.GetBytes("{\"wins\":0,\"losses\":0,\"mt\":-1,\"feed\":[]}")
                    : File.Exists(Path.Combine(CardDir, id + ".png")) ? File.ReadAllBytes(Path.Combine(CardDir, id + ".png")) : new byte[0];
                rs.ContentType = p == "/state" ? "application/json" : "image/png";
                rs.OutputStream.Write(o, 0, o.Length);
            }
            else if (p == "/cmd")
                lock (Q) if (Q.Count < 200) Q.Enqueue(new string[] { q["a"] ?? "", id, q["nm"] ?? "", q["t"] ?? "", q["n"] ?? "" });
        }
        catch { }
        rs.Close();
    }

    // إذا المتصفح ما قدر يحمّل صورة المستخدم، اللعبة بتنزّلها وبتحطها تحت الكادر
    void AddPhoto(string file, string url)
    {
        try
        {
            System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;
            byte[] data; using (System.Net.WebClient w = new System.Net.WebClient()) data = w.DownloadData(url);
            using (Bitmap av = new Bitmap(new MemoryStream(data)))
            using (Bitmap card = new Bitmap(new MemoryStream(File.ReadAllBytes(file))))
            using (Bitmap res = new Bitmap(card.Width, card.Height))
            {
                using (Graphics g = Graphics.FromImage(res))
                {
                    float k = card.Width / 400f;
                    System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
                    path.AddEllipse(60 * k, 50 * k, 280 * k, 280 * k);
                    g.SetClip(path); g.DrawImage(av, 60 * k, 50 * k, 280 * k, 280 * k); g.ResetClip();
                    g.DrawImage(card, 0, 0, card.Width, card.Height);
                }
                res.Save(file, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        catch { }
    }

    string UserCard(string id)
    {
        try
        {
            FileInfo best = null;
            foreach (FileInfo f in new DirectoryInfo(Path.Combine(Path.GetTempPath(), "asmaro_gta")).GetFiles("c_" + id + "_*.png"))
                if (best == null || f.LastWriteTime > best.LastWriteTime) best = f;
            return best == null ? null : best.FullName;
        }
        catch { return null; }
    }

    void Do(string[] c, int now)
    {
        string a = c[0];
        if (c[1].Length > 0 && c[2].Length > 0)
        {
            Names[c[1]] = c[2];
            try { List<string> l = new List<string>(); foreach (KeyValuePair<string, string> kv in Names) l.Add(kv.Key + "=" + kv.Value); File.WriteAllLines(Path.Combine(Save, "names.txt"), l.ToArray()); } catch { }
        }
        int t, n; if (!int.TryParse(c[3], out t) || t <= 0) t = 10; t = Math.Min(t, 120);
        if (!int.TryParse(c[4], out n) || n <= 0) n = 1;
        if (a == "dh_frame") { if (now >= ShieldEnd) Frames = Math.Min(1000, Frames + n); return; }
        if (a == "dh_vip") { Vip(c[1], c[2], n, now); return; }
        n = Math.Min(n, 10);
        if (a == "dh_spin")
        {
            if (Locked && Stage < Parts && P.IsInVehicle() && P.CurrentVehicle.EngineHealth > 0f) { Show("LOCKED", "Race already started", 1500); return; }
            ToTop(); Driver = c[1]; DriverName = c[2];
            StartWheel(now);
            return;
        }
        if (a == "dh_shield") { ShieldEnd = Math.Max(now, ShieldEnd) + t * 1000; Show("SHIELD!", "", 1500); return; }
        Entity me = P.IsInVehicle() ? (Entity)P.CurrentVehicle : (Entity)P;
        if (a == "dh_turbo") { TurboEnd = Math.Max(now, TurboEnd) + Math.Min(t, 8) * 1000; return; }
        if (a == "dh_finish" || a == "dh_back")
        {
            if (TowT0 >= 0) return;
            bool toEnd = a == "dh_finish";
            StartVortex(me, toEnd ? Fin - F * (FinishR + 14f) + new Vector3(0f, 0f, 1.5f) : Spawn() + new Vector3(0f, 0f, 1.5f), toEnd, now);
            return;
        }
        if (a == "dh_rescue") { Rescue(me, now); return; }
        if (now < ShieldEnd) { Show("BLOCKED", "Shield is on", 900); return; }
        Vector3 fw = me.ForwardVector; fw.Z = 0f; fw.Normalize();
        Vector3 side = new Vector3(fw.Y, -fw.X, 0f);
        if (a == "dh_left" || a == "dh_right") { SteerDir = a == "dh_left" ? 1f : -1f; SlideEnd = now + 700; }
        else if (a == "dh_gas") me.Velocity = me.Velocity + fw * 12f;
        else if (a == "dh_reverse") me.Velocity = me.Velocity - fw * 14f;
        else if (a == "dh_meteor") { for (int i = 0; i < Math.Min(n, 3); i++) Meteor(me, i, now); Show("METEOR!", "", 1000); }
        else if (a == "dh_bump") me.Velocity = me.Velocity + side * (R.Next(2) == 0 ? -3f : 3f) + new Vector3(0f, 0f, 1.2f);
        else if (a == "dh_break")
        {
            float from = Vector3.Dot(me.Position - L, F) + Math.Max(10f, me.Velocity.Length() * 0.5f);
            List<Entity> road = new List<Entity>();
            foreach (Entity e in Props)
            {
                if (e == null || !e.Exists() || e.Model.Hash != Model1 || Broken.Contains(e)) continue;
                float ed = Vector3.Dot(e.Position - L, F);
                if (ed > from && ed < from + 60f) road.Add(e);
            }
            road.Sort((u, w) => Vector3.Dot(u.Position - L, F).CompareTo(Vector3.Dot(w.Position - L, F)));
            for (int i = 0; i < road.Count && i < 3 && Broken.Count < 12; i++) { Broken.Add(road[i]); BrokenPos.Add(road[i].Position); }
            BreakEnd = now + t * 1000; Show("FLOOR BROKEN!", "", 1500);
        }
        else if (a == "dh_mine")
        {
            Vector3 g, md = Path3(me);
            if (!OnTrack(me, 0f, 0f, out g)) g = me.Position + md * Math.Max(14f, me.Velocity.Length());
            MakeMine(g, now + 15000);
        }
        else if (a == "dh_oil") Oil(me, now);
        else if (a == "dh_flip") { if (FlipE == null) { FlipE = me; FlipT0 = now; FlipP = me.Position; FlipV = me.Velocity; FlipYaw = me.Heading; FlipPitch = me.Rotation.X; } }
        else if (a == "dh_ramp") Ramp(me, now);
        else if (a == "dh_truck") { Truck(me, now); Show("WATCH OUT!", "", 900); }
        else if (a == "dh_clowns")
            for (int i = 0; i < 4 + n * 2; i++)
            {
                Vector3 g;
                if (!OnTrack(me, 6f + i % 3 * 2.5f, (i % 5 - 2) * 1.6f, out g)) continue;
                Temp(World.CreatePed(new Model("s_m_y_clown_01"), g + new Vector3(0f, 0f, 1f), me.Heading + 180f), now + 12000, Vector3.Zero);
            }
        else if (a == "dh_table")
            for (int i = 0; i < n + 3; i++)
            {
                Vector3 g;
                if (!OnTrack(me, 4f + i * 4f, (i % 3 - 1) * 2.2f, out g)) continue;
                Model m = new Model(Junk[R.Next(Junk.Length)]);
                if (m.IsValid && m.Request(1000)) Temp(World.CreateProp(m, g + new Vector3(0f, 0f, 0.6f), true, false), now + 12000, Vector3.Zero);
            }
        else if (a == "dh_wheel") BreakQ = Math.Min(Parts, BreakQ + n);
        else if (a == "dh_destroy") { BreakQ = 0; while (P.IsInVehicle() && Stage < Parts) BreakNext(); }
    }

    // ---------------- دولاب: سيارات حقيقية قدامك ومؤشر بيوقف على وحدة ----------------
    readonly List<Vehicle> WheelCars = new List<Vehicle>();
    bool Locked; int Stage, SpinStart;
    static readonly string[] Junk = { "prop_table_03", "prop_chair_01a", "prop_tree_birch_01", "prop_tree_pine_01", "prop_bench_01a", "prop_skip_01a", "prop_barrel_02a", "prop_couch_01", "prop_vend_soda_01", "prop_portaloo_01a", "prop_bin_05a", "prop_fridge_01", "prop_toilet_01", "prop_tv_flat_01", "prop_beach_parasol_01" };

    void StartWheel(int now)
    {
        ClearWheel();
        for (int i = 0; i < 7; i++)
        {
            Model m = new Model(Wheel[R.Next(Wheel.Length)]);
            if (!m.IsValid || !m.Request(1000)) continue;
            Vehicle v = World.CreateVehicle(m, Spawn() + F * 16f + Rt * ((i - 3) * 4.5f) + new Vector3(0f, 0f, 0.8f), Head + 180f);
            m.MarkAsNoLongerNeeded();
            if (v == null) continue;
            v.IsPositionFrozen = true; v.IsInvincible = true; WheelCars.Add(v);
        }
        SpinStart = now; SpinEnd = now + 6000; SpinNext = R.Next(7);
    }

    void WheelTick(int now)
    {
        if (SpinEnd == 0) return;
        int c = WheelCars.Count;
        if (c == 0) { SpinEnd = 0; return; }
        // المؤشر بيمشي بسرعة وبعدين بيبطّي لحتى يوقف (آخر ثانية واقف)
        float k = Math.Min(1f, (now - SpinStart) / 5000f);
        int at = (SpinNext + (int)(34f * (1f - (1f - k) * (1f - k)))) % c;
        Vehicle v = WheelCars[at];
        if (!v.Exists()) { SpinEnd = 0; return; }
        Marker(0, v.Position + new Vector3(0f, 0f, 2.6f), 1.4f, 1.4f, 255, 210, 0, 230);
        Text(v.LocalizedName.ToUpper(), 0.5f, 0.2f, 0.9f, 255, 215, 0);
        string card = UserCard(Driver);
        if (card != null) Sprite(card, 0.9f, 0.3f, 0.28f, 0.8f);
        if (now < SpinEnd) return;
        WheelCars.RemoveAt(at); ClearWheel();
        v.IsPositionFrozen = false; Move(v, Spawn() + new Vector3(0f, 0f, 0.8f));
        P.SetIntoVehicle(v, VehicleSeat.Driver);
        Tune(v); v.IsInvincible = false;
        string plate = Safe(DriverName);
        if (plate.Length > 0) Function.Call(Hash.SET_VEHICLE_NUMBER_PLATE_TEXT, v.Handle, plate.Substring(0, Math.Min(8, plate.Length)));
        Spawned.Add(v); SpinEnd = 0; RoundStart = DateTime.Now; OwnedCar = v;
    }
    void ClearWheel() { foreach (Vehicle v in WheelCars) if (v.Exists()) v.Delete(); WheelCars.Clear(); }

    // ---------------- مكان على المدرج بخط سير السيارة ----------------
    Vector3 Path3(Entity me)
    {
        Vector3 d = me.Velocity.Length() > 5f ? me.Velocity : me.ForwardVector;
        d.Normalize(); return d;
    }
    bool OnTrack(Entity me, float extra, float side, out Vector3 g)
    {
        Vector3 d = Path3(me), r = new Vector3(d.Y, -d.X, 0f);
        Vector3 q = me.Position + d * (Math.Max(14f, me.Velocity.Length() * 1.1f) + extra) + r * side;
        return Ray(q + new Vector3(0f, 0f, 12f), q - new Vector3(0f, 0f, 60f), me, out g);
    }
    bool Ray(Vector3 a, Vector3 b, Entity skip, out Vector3 hit)
    {
        OutputArgument oh = new OutputArgument(), oe = new OutputArgument(), on = new OutputArgument(), oent = new OutputArgument();
        int h = Function.Call<int>((Hash)0x377906D8A31E5586UL, a.X, a.Y, a.Z, b.X, b.Y, b.Z, 17, skip.Handle, 7);
        Function.Call<int>((Hash)0x3D87450E15D98694UL, h, oh, oe, on, oent);
        hit = oe.GetResult<Vector3>();
        return oh.GetResult<bool>();
    }

    // ---------------- شاحنة قدامك بنص طريقك (حتى بالهوا) ----------------
    void Truck(Entity me, int now)
    {
        Model m = new Model("tiptruck");
        if (!m.Request(2000)) return;
        Vector3 d = Path3(me);
        Vector3 at = me.Position + d * (16f + me.Velocity.Length() * 0.5f);
        Vehicle tr = World.CreateVehicle(m, at, (float)(Math.Atan2(d.X, -d.Y) * 180.0 / Math.PI));
        if (tr == null) return;
        tr.IsInvincible = true;
        Function.Call((Hash)0x89F149B6131E57DAUL, tr.Handle, false); // بلا جاذبية لحتى ما توقع
        Temp2(tr, now + 5000, Vector3.Zero);
        Temps[Temps.Count - 1].Chase = true; Temps[Temps.Count - 1].Dir = d;
    }
    Entity RampE; Vector3 RampG, RampD; int RampT0, RampEnd; float RampPitch, RampLen, RampYaw; bool RampTurn, RampChecked;
    float SlopeAt(Vector3 g, Vector3 d, Entity skip)
    {
        Vector3 g2;
        if (!Ray(g + d * 2f + new Vector3(0f, 0f, 8f), g + d * 2f - new Vector3(0f, 0f, 8f), skip, out g2)) return 0f;
        return (float)(Math.Atan2(g2.Z - g.Z, 2.0) * 180.0 / Math.PI);
    }
    void Ramp(Entity me, int now)
    {
        Vector3 g, d = Path3(me); d.Z = 0f; d.Normalize();
        Vector3 q = me.Position + d * Math.Max(7f, me.Velocity.Length() * 0.7f);
        if (!Ray(q + new Vector3(0f, 0f, 10f), q - new Vector3(0f, 0f, 40f), me, out g)) return;
        Model m = new Model("prop_mp_ramp_01"); // الرامبا الصغيرة
        if (!m.IsValid || !m.Request(2000)) return;
        Vector3 mn, mx; Dims(m, out mn, out mx);
        if (RampE != null && RampE.Exists()) RampE.Delete();
        RampPitch = SlopeAt(g, d, me);
        Prop e = World.CreateProp(m, g, false, false);
        if (e == null) return;
        RampTurn = mx.X - mn.X > mx.Y - mn.Y; RampLen = Math.Max(mx.X - mn.X, mx.Y - mn.Y);
        RampG = g - new Vector3(0f, 0f, mn.Z); RampD = d;
        RampYaw = (float)(Math.Atan2(-d.X, d.Y) * 180.0 / Math.PI) + (RampTurn ? 90f : 0f);
        RampE = e; RampT0 = now; RampEnd = now + 4000; RampChecked = false; Deco.Add(e);
        RampSet(false);
    }
    void RampSet(bool flip)
    {
        if (flip) RampYaw += 180f;
        // الميلان مع النزلة: إذا المجسم ملفوف بالعرض بيصير roll
        float sign = flip ? -1f : 1f;
        float px = RampTurn ? 0f : RampPitch * sign, roll = RampTurn ? -RampPitch * sign : 0f;
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, RampE.Handle, RampG.X, RampG.Y, RampG.Z, false, false, false);
        Function.Call(Hash.SET_ENTITY_ROTATION, RampE.Handle, px, roll, RampYaw, 2, true);
        RampE.IsPositionFrozen = true;
    }
    void RampTick(Entity me, int now)
    {
        if (RampE == null) return;
        if (!RampE.Exists() || now > RampEnd) { if (RampE.Exists()) RampE.Delete(); RampE = null; return; }
        if (RampChecked || now - RampT0 < 100) return;
        RampChecked = true;
        // الطرف العالي لازم يكون لقدام، وإذا لأ منبرمها
        float off = RampLen * 0.35f, tan = (float)Math.Tan(RampPitch * Math.PI / 180.0);
        Vector3 up = new Vector3(0f, 0f, 4f), a, b;
        Vector3 near = RampG - RampD * off + new Vector3(0f, 0f, -tan * off), far = RampG + RampD * off + new Vector3(0f, 0f, tan * off);
        if (Ray(near + up, near - up, me, out a) && Ray(far + up, far - up, me, out b) && a.Z - near.Z > b.Z - far.Z + 0.05f) RampSet(true);
    }

    class Mine { public Entity E; public Vector3 P; public int End; }
    readonly List<Mine> Mines = new List<Mine>();
    bool MinesDirty = true;
    // لغم بحري قد الطابة
    void MakeMine(Vector3 ground, int end)
    {
        Mine x = new Mine(); x.P = ground + new Vector3(0f, 0f, 0.5f); x.End = end;
        foreach (string name in new string[] { "xm_prop_x17_mine_01a", "xm_prop_x17_mine_02a", "w_ex_vehiclemine" })
        {
            Model m = new Model(name);
            if (!m.IsValid || !m.Request(1000)) continue;
            Vector3 mn, mx; Dims(m, out mn, out mx);
            if (mx.X - mn.X > 1.5f) continue;
            x.E = World.CreateProp(m, x.P, false, false);
            if (x.E != null) { x.E.IsPositionFrozen = true; x.E.IsCollisionEnabled = false; break; }
        }
        Mines.Add(x);
    }
    void KillMine(int i) { if (Mines[i].E != null && Mines[i].E.Exists()) Mines[i].E.Delete(); Mines.RemoveAt(i); }
    void MinesTick(Entity me, int now)
    {
        if (MinesDirty && Decorated)
        {
            MinesDirty = false;
            while (Mines.Count > 0) KillMine(0);
            float[] md = { 480f, 488f, 496f, 503f }, mx = { -6f, 6f, -2f, 8f };
            for (int i = 0; i < md.Length; i++) MakeMine(At(md[i], mx[i], -FloorDrop + Surf), int.MaxValue);
        }
        for (int i = Mines.Count - 1; i >= 0; i--)
        {
            Mine x = Mines[i];
            if (now > x.End) { KillMine(i); continue; }
            if (x.E == null) Marker(28, x.P, 0.4f, 0.4f, 20, 20, 20, 255);
            if (now >= ShieldEnd && me.Position.DistanceTo(x.P) < 3.2f) { KillMine(i); Crash(me, Path3(me)); }
        }
    }

    Vector3 OilC, OilA; int OilEnd, SlipEnd;
    void Oil(Entity me, int now)
    {
        Vector3 g, d = Path3(me); d.Z = 0f; d.Normalize();
        if (!OnTrack(me, 0f, 0f, out g)) return;
        float p = (float)(SlopeAt(g, d, me) * Math.PI / 180.0);
        OilC = g + new Vector3(0f, 0f, 0.08f); OilA = d * (float)Math.Cos(p) + new Vector3(0f, 0f, (float)Math.Sin(p)); OilEnd = now + 8000;
    }
    void OilTick(Entity me, int now)
    {
        if (now < OilEnd)
        {
            Vector3 b = new Vector3(OilA.Y, -OilA.X, 0f); b.Normalize();
            Vector3 last = OilC + OilA * 6f;
            for (int i = 1; i <= 20; i++)
            {
                float a = i * 6.2832f / 20f, r = 1f + 0.18f * (float)Math.Sin(a * 3f);
                Vector3 q = OilC + OilA * ((float)Math.Cos(a) * 6f * r) + b * ((float)Math.Sin(a) * 4.5f * r);
                Tri(OilC, last, q, 8, 7, 10); last = q;
            }
            if (now >= ShieldEnd && me.Position.DistanceTo(OilC) < 6f) SlipEnd = now + 2500;
        }
        if (SlipEnd == 0 || !P.IsInVehicle()) return;
        bool slip = now < SlipEnd;
        Function.Call(Hash.SET_VEHICLE_REDUCE_GRIP, P.CurrentVehicle.Handle, slip);
        if (slip) Function.Call((Hash)0x42A8EC77D5150CBEUL, P.CurrentVehicle.Handle, (float)Math.Sin(now / 160.0) * 0.45f);
        else SlipEnd = 0;
    }

    Entity FlipE; int FlipT0; Vector3 FlipP, FlipV; float FlipYaw, FlipPitch;
    void FlipTick(int now)
    {
        if (FlipE == null) return;
        if (!FlipE.Exists()) { FlipE = null; return; }
        float k = Math.Min(1f, (now - FlipT0) / 800f), e = Ease(k);
        Vector3 p = FlipP + new Vector3(0f, 0f, (float)Math.Sin(Math.PI * k) * 2.5f);
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, FlipE.Handle, p.X, p.Y, p.Z, false, false, false);
        Function.Call(Hash.SET_ENTITY_ROTATION, FlipE.Handle, FlipPitch * (float)Math.Cos(Math.PI * e), 0f, FlipYaw + 180f * e, 2, true);
        FlipE.Velocity = Vector3.Zero;
        if (k >= 1f) { FlipE.Velocity = FlipV * -0.6f; FlipE = null; }
    }

    Vector3 LastPos; bool HasLast; int LastSaved;
    void SaveSpot(Entity me, int now)
    {
        if (Flying || now - LastSaved < 300 || !P.IsInVehicle() || TowT0 >= 0 || FlipE != null) return;
        Vector3 pos = me.Position, hit;
        if (Vector3.Dot(pos - L, F) > 0f || Math.Abs(Vector3.Dot(pos - L, Rt)) > LaneW * 0.4f) return;
        if (Function.Call<float>(Hash.GET_ENTITY_UPRIGHT_VALUE, me.Handle) < 0.5f) return;
        if (!Ray(pos, pos - new Vector3(0f, 0f, 3f), me, out hit)) return;
        LastPos = hit; HasLast = true; LastSaved = now;
    }
    void Rescue(Entity me, int now)
    {
        if (!HasLast) return;
        float p = SlopeAt(LastPos, F, me);
        Vector3 q = LastPos + new Vector3(0f, 0f, 1.2f);
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, me.Handle, q.X, q.Y, q.Z, false, false, false);
        Function.Call(Hash.SET_ENTITY_ROTATION, me.Handle, p, 0f, Head, 2, true);
        me.Velocity = F * 8f; Flying = false; Armed = true; BreakEnd = now;
        Show("BACK ON TRACK", "", 1200);
    }
    void Crash(Entity me, Vector3 d)
    {
        Vector3 p = me.Position;
        me.IsInvincible = false;
        Function.Call(Hash.ADD_EXPLOSION, p.X + d.X * 2f, p.Y + d.Y * 2f, p.Z, 4, 0f, true, false, 1f);
        if (P.IsInVehicle()) Function.Call(Hash.SET_VEHICLE_DAMAGE, me.Handle, 0f, 2f, 0.3f, 1500f, 800f, true);
        Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "LARGE_EXPLOSION_SHAKE", 0.6f);
        me.Velocity = d * -22f + new Vector3(0f, 0f, 8f);
    }

    void Dome(Vector3 c, int now)
    {
        const float T = 6.2832f, rad = 3.4f;
        float spin = now / 600f;
        for (int ring = 0; ring < 5; ring++)
        {
            float lat = -0.3f + ring * 0.36f;
            for (int i = 0; i < 24; i++)
            {
                Vector3 a = Ball(c, rad, lat, spin + i * T / 24f), b = Ball(c, rad, lat, spin + (i + 1) * T / 24f);
                Function.Call(Hash.DRAW_LINE, a.X, a.Y, a.Z, b.X, b.Y, b.Z, 80, 210, 255, 220);
            }
        }
        for (int m = 0; m < 10; m++)
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = Ball(c, rad, -0.3f + i * 0.23f, spin + m * T / 10f), b = Ball(c, rad, -0.3f + (i + 1) * 0.23f, spin + m * T / 10f);
                Function.Call(Hash.DRAW_LINE, a.X, a.Y, a.Z, b.X, b.Y, b.Z, 80, 210, 255, 160);
            }
        Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, c.X, c.Y, c.Z + 2f, 60, 170, 255, 9f, 4f);
    }
    Vector3 Ball(Vector3 c, float rad, float lat, float lon)
    {
        float h = rad * (float)Math.Cos(lat);
        return c + new Vector3(h * (float)Math.Cos(lon), h * (float)Math.Sin(lon), rad * (float)Math.Sin(lat));
    }

    // ---------------- هدية KING VIP ----------------
    const int Parts = 9;
    int BreakQ, NextBreak, VipEnd; string VipFile;
    void Vip(string id, string name, int n, int now)
    {
        if (string.IsNullOrEmpty(id)) id = "asmaro";
        int cups; Cups.TryGetValue(id, out cups); cups += Math.Min(n, 100); Cups[id] = cups;
        try
        {
            List<string> lines = new List<string>();
            foreach (KeyValuePair<string, int> kv in Cups) lines.Add(kv.Key + "=" + kv.Value);
            File.WriteAllLines(Path.Combine(Save, "cups.txt"), lines.ToArray());
            string src = UserCard(id);
            if (src != null) File.Copy(src, CardFile(id, cups), true);
            string file = Path.Combine(Save, "vip_" + id + "_" + DateTime.Now.Ticks + ".png");
            using (Bitmap b = new Bitmap(500, 640))
            using (Graphics g = Graphics.FromImage(b))
            using (Font big = new Font("Arial", 52f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font mid = new Font("Arial", 36f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Pen gold = new Pen(Color.Gold, 12f))
            {
                StringFormat center = new StringFormat(); center.Alignment = StringAlignment.Center;
                g.Clear(Color.FromArgb(235, 18, 8, 12));
                g.DrawRectangle(gold, 6, 6, 488, 628);
                g.DrawString("KING VIP", big, Brushes.Gold, new RectangleF(0, 24, 500, 70), center);
                if (src != null) using (Bitmap av = new Bitmap(new MemoryStream(File.ReadAllBytes(src)))) g.DrawImage(av, 110, 100, 280, 350);
                g.DrawString(name, mid, Brushes.White, new RectangleF(10, 460, 480, 50), center);
                g.DrawString("LEVEL " + (1 + cups / 5), mid, Brushes.Gold, new RectangleF(0, 515, 500, 50), center);
                g.DrawString("CUPS  " + cups, mid, Brushes.White, new RectangleF(0, 570, 500, 50), center);
                b.Save(file, System.Drawing.Imaging.ImageFormat.Png);
            }
            VipFile = file; VipEnd = now + 5000;
        }
        catch { }
        Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "RACE_PLACED", "HUD_AWARDS", true);
    }

    // ---------------- نيزك ----------------
    void Meteor(Entity me, int i, int now)
    {
        Model m = new Model("prop_asteroid_01");
        if (!m.IsValid || !m.Request(2000)) m = new Model("prop_rock_4_big");
        if (!m.Request(2000)) return;
        Vector3 at = me.Position + Path3(me) * (55f + i * 15f) + new Vector3(0f, 0f, 35f + i * 8f);
        Prop e = World.CreateProp(m, at, true, false);
        if (e == null) return;
        Function.Call((Hash)0x4A4722448F18EEF5UL, e.Handle, false);
        Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
        Temp2(e, now + 7000, Vector3.Zero); Temps[Temps.Count - 1].Rock = true;
    }

    // ---------------- المروحة والدولاب بالسما + عقبات الأرض ----------------
    float PathD; int PadAt;
    readonly float[] ObD = { 120f, 140f, 160f, 182f, 205f };
    readonly float[] ObX = { -9f, 8f, -2f, 10f, -8f };
    void Course(Entity me, int now)
    {
        Vector3 pos = me.Position;
        float d = Vector3.Dot(pos - L, F), x = Vector3.Dot(pos - L, Rt), z = pos.Z - L.Z;
        Vector3 up = new Vector3(0f, 0f, 1f);
        if (Flying && PathD < RingD && d >= RingD)
        {
            float dz = z - RingZ, r = (float)Math.Sqrt(x * x + dz * dz);
            if (r < HoopR) { Show("PERFECT!", "", 1500); Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "CHECKPOINT_PERFECT", "HUD_MINI_GAME_SOUNDSET", true); }
        }
        PathD = d;
    }
    float HoopR = 8f;
    // مراوح الهوا (توربين) عالجنبين + دولاب كبير حقيقي بنص الخط
    void SkyProps()
    {
        Fan(FanD1);
        Fan(FanD2);
        Place("stt_prop_hoop_tyre_01a", At(RingD, 0f, RingZ), Head, true);
    }
    const float FanD1 = 105f, FanD2 = 160f;
    const float FanGap = 0.55f; // قديش بتمرق فوق مركز المروحة (من طول الشفرة)
    void Fan(float d)
    {
        Model m = new Model("prop_windmill_01");
        if (!m.IsValid || !m.Request(5000)) { GTA.UI.Screen.ShowSubtitle("~r~Fan model not found"); return; }
        Vector3 mn, mx; Dims(m, out mn, out mx);
        bool turn = mx.X - mn.X < mx.Y - mn.Y;
        float blade = Math.Max(mx.X - mn.X, mx.Y - mn.Y) * 0.5f;
        float t = d / Vf, path = Vz * t - 0.5f * G * t * t + Surf; // خط القفزة
        Vector3 pos = At(d, 0f, path - FanGap * blade - (mx.Z - blade));
        Prop e = World.CreateProp(m, pos, false, false);
        if (e == null) return;
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, e.Handle, pos.X, pos.Y, pos.Z, false, false, false);
        e.Heading = turn ? Head + 90f : Head; e.IsPositionFrozen = true;
        Function.Call(Hash.SET_ENTITY_LOD_DIST, e.Handle, 3000);
        Deco.Add(e); m.MarkAsNoLongerNeeded();
    }
    // centred: at = نص المجسم، وإلا at = كعبه
    void Place(string name, Vector3 at, float heading, bool centred)
    {
        Model m = new Model(name);
        if (!m.IsValid || !m.Request(5000)) { GTA.UI.Screen.ShowSubtitle("~r~Missing model " + name); return; }
        Vector3 mn, mx; Dims(m, out mn, out mx);
        if (centred)
        {
            if (mx.X - mn.X < mx.Y - mn.Y) heading += 90f; // وجّه الفتحة لقدام
            HoopR = Math.Max(mx.Z - mn.Z, 8f) * 0.4f;
        }
        Vector3 mid = (mn + mx) * 0.5f;
        double a = heading * Math.PI / 180.0;
        Vector3 off = new Vector3((float)(mid.X * Math.Cos(a) - mid.Y * Math.Sin(a)), (float)(mid.X * Math.Sin(a) + mid.Y * Math.Cos(a)), centred ? mid.Z : mn.Z);
        Vector3 pos = at - off;
        Prop e = World.CreateProp(m, pos, false, false);
        if (e == null) return;
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, e.Handle, pos.X, pos.Y, pos.Z, false, false, false);
        e.Heading = heading; e.IsPositionFrozen = true;
        Function.Call(Hash.SET_ENTITY_LOD_DIST, e.Handle, 3000);
        Props.Add(e); m.MarkAsNoLongerNeeded();
    }

    // ---------------- 6 تيربو خضر على أرض النزلة ----------------
    readonly Vector3[] PadPos = new Vector3[6], PadDir = new Vector3[6];
    readonly int[] PadHit = new int[6];
    void MakePads()
    {
        List<Vector3> line = new List<Vector3>();
        foreach (It it in Items) if (it.Quat) line.Add(it.P);
        line.Sort((u, w) => Vector3.Dot(u - Start, F).CompareTo(Vector3.Dot(w - Start, F)));
        float[] frac = { 0.08f, 0.23f, 0.38f, 0.53f, 0.68f, 0.82f };
        for (int k = 0; k < 6; k++)
        {
            float want = DL * frac[k];
            for (int i = 1; i < line.Count; i++)
            {
                float d0 = Vector3.Dot(line[i - 1] - Start, F), d1 = Vector3.Dot(line[i] - Start, F);
                if (d1 < want || d1 - d0 < 0.01f) continue;
                PadPos[k] = Vector3.Lerp(line[i - 1], line[i], (want - d0) / (d1 - d0));
                Vector3 t = line[i] - line[i - 1]; t.Normalize(); PadDir[k] = t;
                break;
            }
        }
    }
    void Pads(Entity me, int now)
    {
        for (int k = 0; k < 6; k++)
        {
            Vector3 t = PadDir[k];
            if (t.Length() < 0.5f) continue;
            Vector3 up = Vector3.Cross(Rt, t); up.Normalize(); if (up.Z < 0f) up = up * -1f;
            Vector3 c = PadPos[k] + up * (Surf + 0.25f);
            Vector3 rel = me.Position - c;
            if (rel.Length() > 350f) continue;
            for (int i = -1; i <= 1; i++) // 3 أسهم
            {
                Vector3 m = c + t * (i * 3.5f), tip = m + t * 2f, lf = m - Rt * 4f - t, rg = m + Rt * 4f - t;
                Quad(lf, tip, tip - t * 1.5f, lf - t * 1.5f, 40, 255, 80);
                Quad(tip, rg, rg - t * 1.5f, tip - t * 1.5f, 40, 255, 80);
            }
            if (P.IsInVehicle() && now - PadHit[k] > 3000 && Math.Abs(Vector3.Dot(rel, t)) < 7f && Math.Abs(Vector3.Dot(rel, Rt)) < 5f && Math.Abs(Vector3.Dot(rel, up)) < 4f)
            {
                PadHit[k] = now; TurboEnd = Math.Max(TurboEnd, now + 1800);
                me.Velocity = me.Velocity + t * 12f;
                Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "CHECKPOINT_NORMAL", "HUD_MINI_GAME_SOUNDSET", true);
            }
        }
    }

    void Obstacles()
    {
        float z = -FloorDrop + Surf;
        // فتحة بالأرض
        foreach (Entity e in Floor)
        {
            if (!e.Exists()) continue;
            float d = Vector3.Dot(e.Position - L, F), x = Vector3.Dot(e.Position - L, Rt);
            if (e.Position.Z < L.Z && Math.Abs(d - ObD[0]) < 8f && Math.Abs(x - ObX[0]) < 6f) { e.Delete(); break; }
        }
        Put("stt_prop_ramp_jump_xs", At(ObD[1], ObX[1], z), Head);
        for (int i = 2; i < 4; i++)
        {
            Vector3 c = At(ObD[i], ObX[i], z);
            for (int k = -1; k <= 1; k++) Put("prop_barrel_02a", c + Rt * (k * 4f) - F * 4f, 0f);
        }
        Put("p_ld_stinger_s", At(ObD[4], ObX[4], z), Head);
    }

    // ---------------- تكسير: 4 دواليب، بواب، قزاز، موتور ----------------
    void BreakNext()
    {
        if (!P.IsInVehicle() || Stage >= Parts) return;
        Vehicle v = P.CurrentVehicle; int h = v.Handle;
        v.IsInvincible = false;
        Function.Call(Hash.SET_VEHICLE_CAN_BE_VISIBLY_DAMAGED, h, true);
        Function.Call((Hash)0x29B18B4FD460CA8FUL, h, true); // الدواليب بتنكسر
        if (Stage == 0) Door(h, 0);
        else if (Stage == 1) Door(h, 1);
        else if (Stage == 2) for (int i = 0; i < 8; i++) Function.Call(Hash.SMASH_VEHICLE_WINDOW, h, i);
        else if (Stage <= 6)
        {
            int[] wheel = { 2, 0, 1, 3 };
            Function.Call((Hash)0xD4D4F6A4AB575A33UL, h, wheel[Stage - 3], true, false, false);
        }
        else if (Stage == 7) for (int i = 2; i < 6; i++) Door(h, i);
        else
        {
            Model m = new Model("prop_car_engine_01");
            if (m.IsValid && m.Request(1000))
            {
                Prop en = World.CreateProp(m, v.Position + v.ForwardVector * 1.6f + new Vector3(0f, 0f, 1.2f), true, false);
                if (en != null) { en.Velocity = v.Velocity * 0.5f + new Vector3(0f, 0f, 9f); Deco.Add(en); }
            }
            Function.Call(Hash.SET_VEHICLE_ENGINE_HEALTH, h, -100f);
            Function.Call(Hash.SET_VEHICLE_UNDRIVEABLE, h, true);
        }
        Stage++;
    }
    void Door(int h, int i) { Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN, h, i, false); }

    // F11: بيكتب رقم المجسم اللي تحتك
    void Probe()
    {
        OutputArgument oh = new OutputArgument(), oe = new OutputArgument(), on = new OutputArgument(), oent = new OutputArgument();
        Vector3 a = P.Position, b = a - new Vector3(0f, 0f, 8f);
        int h = Function.Call<int>((Hash)0x377906D8A31E5586UL, a.X, a.Y, a.Z, b.X, b.Y, b.Z, 17, P.Handle, 7);
        Function.Call<int>((Hash)0x3D87450E15D98694UL, h, oh, oe, on, oent);
        int en = oent.GetResult<int>();
        string s = en != 0 && Function.Call<bool>(Hash.DOES_ENTITY_EXIST, en) ? "model " + Function.Call<int>(Hash.GET_ENTITY_MODEL, en) : "no object";
        GTA.UI.Screen.ShowSubtitle(s + (oh.GetResult<bool>() ? "  z " + oe.GetResult<Vector3>().Z.ToString("0.0") : "  nothing below"), 8000);
    }

    void Temp(Entity e, int end, Vector3 v) { if (e != null) { Temp2(e, end, v); } }
    void Temp2(Entity e, int end, Vector3 v) { Tmp x = new Tmp(); x.E = e; x.End = end; x.V = v; Temps.Add(x); }

    void EndCam() { if (Cam != null) { World.RenderingCamera = null; Cam.Delete(); Cam = null; } }

    void Extra(int now)
    {
        string[] c = null;
        if (now >= SpinEnd && TowT0 < 0) lock (Q) if (Q.Count > 0) c = Q.Dequeue();
        if (c != null) { try { Do(c, now); } catch { } }

        WheelTick(now);

        Entity me = P.IsInVehicle() ? (Entity)P.CurrentVehicle : (Entity)P;
        if (now < ShieldEnd)
        {
            me.IsInvincible = true;
            Dome(me.Position, now);
            Text("SHIELD " + ((ShieldEnd - now) / 1000 + 1), 0.5f, 0.9f, 0.6f, 90, 190, 255);
        }
        if (ShieldEnd > 0 && now >= ShieldEnd) { me.IsInvincible = false; ShieldEnd = 0; }
        TurboTick(now);
        if (TowT0 >= 0) VortexTick(now);
        HitTick(me, now);
        if (BreakQ > 0 && now >= NextBreak && P.IsInVehicle()) { BreakNext(); BreakQ--; NextBreak = now + 700; }
        Course(me, now);
        RampTick(me, now);
        MinesTick(me, now);
        OilTick(me, now);
        FlipTick(now);
        SaveSpot(me, now);
        Pads(me, now);
        for (int i = Temps.Count - 1; i >= 0; i--)
        {
            Tmp x = Temps[i];
            if (!x.E.Exists() || now > x.End) { if (x.E.Exists()) x.E.Delete(); Temps.RemoveAt(i); continue; }
            if (x.V != Vector3.Zero) x.E.Velocity = x.V;
            if (x.Rock && !x.Done)
            {
                Vector3 to = me.Position - x.E.Position; float dist = to.Length(); to.Normalize();
                x.E.Velocity = to * 38f;
                Ptfx("veh_backfire", x.E.Position - to * 1.5f, 0f, 6f);
                Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, x.E.Position.X, x.E.Position.Y, x.E.Position.Z, 255, 110, 10, 14f, 8f);
                if (dist < 5f && now >= ShieldEnd) { x.Done = true; x.End = now; Crash(me, to * -1f); }
            }
            if (x.Chase && !x.Done)
            {
                x.E.Velocity = x.Dir * -28f;
                if (now >= ShieldEnd && (x.E.Position.DistanceTo(me.Position) < 6.5f || Function.Call<bool>((Hash)0x17FFC1B2BA35A494UL, x.E.Handle, me.Handle)))
                { x.Done = true; x.End = now + 2500; Crash(me, x.Dir); }
            }
            if (!x.Chase && !x.Rock && !x.Bumped && now >= ShieldEnd && P.IsInVehicle() && x.E.Position.DistanceTo(me.Position) < 3.5f)
            {
                x.Bumped = true;
                me.Velocity = me.Velocity * 0.55f + new Vector3(0f, 0f, 2.5f);
                Function.Call(Hash.SET_VEHICLE_DAMAGE, me.Handle, (float)(R.NextDouble() - 0.5), 2f, 0.2f, 600f, 500f, true);
                Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "SMALL_EXPLOSION_SHAKE", 0.5f);
            }
            if (now < ShieldEnd && x.E.Position.DistanceTo(me.Position) < 7f) { x.E.Delete(); Temps.RemoveAt(i); }
        }
        if (Broken.Count > 0)
        {
            bool fix = now > BreakEnd;
            for (int i = 0; i < Broken.Count; i++)
            {
                if (!Broken[i].Exists()) continue;
                Vector3 p = fix ? BrokenPos[i] : Broken[i].Position - new Vector3(0f, 0f, Broken[i].Position.Z > BrokenPos[i].Z - 40f ? 0.6f : 0f);
                Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, Broken[i].Handle, p.X, p.Y, p.Z, false, false, false);
            }
            if (fix) { Broken.Clear(); BrokenPos.Clear(); }
        }
        Scenery(now);
    }

    // ---------------- تيربو سلس + نار من الإشكمون + شرار من الدواليب ----------------
    float Boost; int Fr; bool PadHeld;
    void TurboTick(int now)
    {
        // صفر النومباد: تيربو طول ما هو مكبوس، وبيوقف أول ما تشيل إيدك
        bool held = Menu == 0 && Picking == null && !Flying && P.IsInVehicle() && Game.IsKeyPressed(Keys.NumPad0);
        if (held)
        {
            if (!PadHeld) Function.Call((Hash)0x2206BF9A37B7F724UL, "RaceTurbo", 0, false);
            TurboEnd = Math.Max(TurboEnd, now + 100);
        }
        else if (PadHeld && TurboEnd <= now + 100) { TurboEnd = 0; Boost = 0f; }
        PadHeld = held;
        float target = now < TurboEnd ? 1.5f : 0f;
        Boost = target > Boost ? Math.Min(target, Boost + 0.1f) : Math.Max(target, Boost - 0.02f);
        if (Boost <= 0.1f || !P.IsInVehicle()) return;
        Vehicle v = P.CurrentVehicle;
        bool air = Function.Call<bool>(Hash.IS_ENTITY_IN_AIR, v.Handle);
        if (!air)
        {
            Vector3 f = v.ForwardVector;
            float cur = Vector3.Dot(v.Velocity, f), cap = 48f + 14f * Boost;
            if (cur > -2f && cur < cap) v.Velocity = v.Velocity + f * Math.Min(cap - cur, 0.5f * Boost);
        }
        Flames(v, air);
    }
    public void Flames(Vehicle v, bool air)
    {
        if (++Fr % 2 != 0) return;
        Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
        List<Vector3> ex = Bones(v, "exhaust", "exhaust_2", "exhaust_3", "exhaust_4");
        if (ex.Count == 0) { ex.Add(v.Position - v.ForwardVector * 2.3f); }
        foreach (Vector3 q in ex)
        {
            Ptfx("veh_backfire", q, v.Heading, 1.6f);
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, q.X, q.Y, q.Z, 255, 120, 20, 3.5f, 4f);
        }
        if (air || v.Speed < 5f) return;
        Vector3 back = v.ForwardVector * -1f;
        foreach (Vector3 w in Bones(v, "wheel_lr", "wheel_rr", "wheel_r"))
        {
            Vector3 q = w - new Vector3(0f, 0f, 0.32f);
            if (Fr % 6 == 0) Ptfx("ent_brk_sparking_wires", q, v.Heading, 0.8f);
            for (int i = 0; i < 7; i++)
            {
                Vector3 a = q + back * (float)(R.NextDouble() * 0.6) + new Vector3(0f, 0f, (float)(R.NextDouble() * 0.2));
                Vector3 b = a + back * (float)(0.15 + R.NextDouble() * 0.75) + new Vector3(0f, 0f, (float)(R.NextDouble() * 0.22));
                Function.Call(Hash.DRAW_LINE, a.X, a.Y, a.Z, b.X, b.Y, b.Z, 255, R.Next(120, 240), 40, 255);
            }
        }
    }
    List<Vector3> Bones(Vehicle v, params string[] names)
    {
        List<Vector3> l = new List<Vector3>();
        foreach (string n in names)
        {
            int i = Function.Call<int>(Hash.GET_ENTITY_BONE_INDEX_BY_NAME, v.Handle, n);
            if (i != -1) l.Add(Function.Call<Vector3>(Hash.GET_WORLD_POSITION_OF_ENTITY_BONE, v.Handle, i));
        }
        return l;
    }
    void Ptfx(string fx, Vector3 q, float heading, float sc)
    {
        Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
        Function.Call(Hash.START_PARTICLE_FX_NON_LOOPED_AT_COORD, fx, q.X, q.Y, q.Z, 0f, 0f, heading, sc, false, false, false);
    }

    // ---------------- مدرجات ويافطات من أغراض اللعبة نفسها ----------------
    float BleachTurn, GantryH = 6f; int Measured;
    bool Put(string name, Vector3 ground, float heading)
    {
        Model m = new Model(name);
        if (!m.IsValid || !m.Request(2000)) return false;
        Vector3 mn, mx; Dims(m, out mn, out mx);
        Vector3 p = ground - new Vector3(0f, 0f, mn.Z); // القاعدة عالأرض تماماً
        Prop e = World.CreateProp(m, p, false, false);
        if (e == null) return false;
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, e.Handle, p.X, p.Y, p.Z, false, false, false);
        e.Heading = heading; e.IsPositionFrozen = true;
        Function.Call((Hash)0x5927F96A78577363UL, e.Handle, 3000);
        Deco.Add(e);
        return true;
    }

    void Gantry(Vector3 ground)
    {
        Model m = new Model("stt_prop_race_gantry_01");
        if (!m.IsValid || !m.Request(2000)) return;
        Vector3 mn, mx; Dims(m, out mn, out mx);
        GantryH = Math.Max(5f, Math.Min(12f, mx.Z - mn.Z));
        Put("stt_prop_race_gantry_01", ground, mx.Y - mn.Y > mx.X - mn.X ? Head + 90f : Head);
    }

    void Scenery(int now)
    {
        // القياس بعد ما المجسمات تصير محمّلة
        if (Measured == 0) Measured = now + 700;
        if (now < Measured) return;
        Vector3 startSign = Start - F * 6f + new Vector3(0f, 0f, Surf), endSign = At(FinishD + 13f, 0f, -FloorDrop + Surf);
        if (!Decorated)
        {
            Decorated = true;
            Measure();
            startSign = Start - F * 6f + new Vector3(0f, 0f, Surf); endSign = At(FinishD + 13f, 0f, -FloorDrop + Surf);
            float z = -FloorDrop + Surf;
            string[] peds = { "a_m_y_beach_01", "a_f_y_hipster_01", "a_m_y_hipster_01", "a_f_y_tourist_01" };
            foreach (int s in new int[] { -1, 1 })
            {
                float turn = Head - 90f * s + BleachTurn;
                for (int i = 0; i < 9; i++) Put("prop_bleachers_03", At(FinishD - 115f + i * 15f, s * 2f * LaneW, z), turn);
                for (int i = 0; i < 4; i++) Put("prop_bleachers_03", Start - F * (80f - i * 17f) + Rt * (s * 2f * LaneW) + new Vector3(0f, 0f, Surf), turn);
                for (int i = 0; i < 14; i++)
                {
                    Ped x = World.CreatePed(new Model(peds[(i + s + 1) % 4]), At(FinishD - 112f + i * 9f, s * 1.6f * LaneW, z + 1f), Head + 90f * s);
                    if (x == null) continue;
                    x.BlockPermanentEvents = true; Deco.Add(x);
                    Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, x.Handle, "WORLD_HUMAN_CHEERING", 0, true);
                }
            }
            Gantry(startSign); Gantry(endSign);
            SkyProps();
            ToTop();
        }
        Board3D(startSign);
        Board3D(endSign);
    }

    // يافطة 3D راكبة فوق البوابة: الكتابة بالعربي والإنكليزي
    List<int[]> Ink;
    void MakeInk()
    {
        Ink = new List<int[]>();
        using (Bitmap b = new Bitmap(200, 56))
        using (Graphics g = Graphics.FromImage(b))
        using (Font ar = new Font("Arial", 27f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (Font en = new Font("Arial", 19f, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            StringFormat mid = new StringFormat(); mid.Alignment = StringAlignment.Center;
            g.Clear(Color.Black);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
            g.DrawString("أوفرلاي أسمارو", ar, Brushes.White, new RectangleF(0, -2, 200, 32), mid);
            g.DrawString("OVERLYASMARO", en, Brushes.White, new RectangleF(0, 29, 200, 28), mid);
            for (int y = 0; y < 56; y++)
                for (int x = 0; x < 200; x++)
                {
                    if (b.GetPixel(x, y).R < 128) continue;
                    int e = x; while (e < 199 && b.GetPixel(e + 1, y).R >= 128) e++;
                    Ink.Add(new int[] { x, y, e - x + 1 }); x = e;
                }
        }
    }

    void Board3D(Vector3 ground)
    {
        if (P.Position.DistanceTo(ground) > 230f) return;
        if (Ink == null) MakeInk();
        float face = Vector3.Dot(P.Position - ground, F) < 0f ? -1f : 1f;
        Vector3 up = new Vector3(0f, 0f, 1f), right = Rt * -face;
        float W = Math.Min(28f, LaneW * 2.6f), px = W / 200f, H = 56f * px;
        Vector3 o = ground + up * (GantryH + H + 0.3f) - right * (W / 2f);
        Quad(o - right * 0.5f + up * 0.5f, o + right * (W + 0.5f) + up * 0.5f, o + right * (W + 0.5f) - up * (H + 0.3f), o - right * 0.5f - up * (H + 0.3f), 190, 16, 34);
        Vector3 f = F * (face * 0.08f);
        Quad(o + f, o + right * W + f, o + right * W - up * H + f, o - up * H + f, 12, 10, 12);
        // عمودين من الأرض لليافطة
        foreach (float side in new float[] { 0f, W })
        {
            Vector3 top = o + right * side - up * H, foot = new Vector3(top.X, top.Y, ground.Z);
            Quad(foot - right * 0.35f, foot + right * 0.35f, top + right * 0.35f, top - right * 0.35f, 70, 72, 78);
        }
        foreach (int[] k in Ink)
        {
            Vector3 a = o + F * (face * 0.16f) + right * (k[0] * px) - up * (k[1] * px), b = a + right * (k[2] * px);
            bool red = k[1] < 30;
            Quad(a, b, b - up * px, a - up * px, 240, red ? 35 : 240, red ? 50 : 240);
        }
    }

    // ---------------- دوّامة: بتسحب السيارة وبتنقلها لخط البداية ----------------
    Vector3 VFrom, VGate, VTo; Entity VEnt;
    void Vortex(Vector3 c, int now)
    {
        const float T = 6.2832f;
        for (int arm = 0; arm < 6; arm++)
        {
            Vector3 last = c;
            for (int i = 1; i <= 22; i++)
            {
                float k = i / 22f, a = arm * T / 6f + k * 4.5f - now / 220f;
                Vector3 q = c + Rt * ((float)Math.Cos(a) * 7f * k) + new Vector3(0f, 0f, (float)Math.Sin(a) * 7f * k) + F * (float)Math.Sin(k * 3f) * 1.5f;
                Function.Call(Hash.DRAW_LINE, last.X, last.Y, last.Z, q.X, q.Y, q.Z, arm % 2 == 0 ? 255 : 120, 40, arm % 2 == 0 ? 60 : 255, 255);
                Tri(c, last, q, arm % 2 == 0 ? 120 : 45, 10, arm % 2 == 0 ? 30 : 140);
                last = q;
            }
        }
        Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, c.X, c.Y, c.Z, 190, 60, 255, 18f, 6f);
    }
    static float Ease(float k) { k = Math.Max(0f, Math.Min(1f, k)); return k * k * (3f - 2f * k); }
    bool ToEnd;
    void StartVortex(Entity me, Vector3 target, bool toEnd, int now)
    {
        TowT0 = now; ToEnd = toEnd; Flying = false; SlideEnd = 0;
        Vector3 fw = me.ForwardVector;
        VEnt = me; VFrom = me.Position; VGate = me.Position + fw * 16f + new Vector3(0f, 0f, 3f); VTo = target;
        me.IsPositionFrozen = true;
        Cam = World.CreateCamera(me.Position - fw * 16f + new Vector3(0f, 0f, 5f), Vector3.Zero, 60f);
        Cam.PointAt(me); World.RenderingCamera = Cam;
        Show("VORTEX!", toEnd ? "TO THE FINISH" : "BACK TO START", 2000);
    }
    void VortexTick(int now)
    {
        float t = (now - TowT0) / 1000f;
        if (!VEnt.Exists()) { TowT0 = -1; EndCam(); return; }
        Vector3 pos;
        if (t < 1.8f) pos = VFrom + (VGate - VFrom) * Ease(t / 1.8f);
        else pos = VGate + (VTo - VGate) * Ease((t - 1.8f) / 4f) + new Vector3(0f, 0f, (float)Math.Sin(Math.PI * Ease((t - 1.8f) / 4f)) * 45f);
        Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, VEnt.Handle, pos.X, pos.Y, pos.Z, false, false, false);
        VEnt.Heading = Head + 720f * Ease((t - 1.8f) / 4f);
        if (Cam != null) Cam.Position = pos - F * 16f + new Vector3(0f, 0f, 5f);
        if (t < 2.6f) Vortex(VGate, now);
        if (t > 4.2f) Vortex(VTo, now);
        if (t >= 5.8f)
        {
            TowT0 = -1; VEnt.IsPositionFrozen = false; Move(VEnt, VTo); EndCam(); Armed = !ToEnd;
        }
    }

    // ---------------- ضرب فريم + زيحان ----------------
    int Frames, HitEnd, NextHit, SlideEnd; float SteerDir;
    void HitTick(Entity me, int now)
    {
        if (now < SlideEnd && P.IsInVehicle()) Function.Call((Hash)0x42A8EC77D5150CBEUL, P.CurrentVehicle.Handle, SteerDir * 0.35f);
        if (now < ShieldEnd) { Frames = 0; HitEnd = 0; return; }
        if (Frames > 0 && now >= NextHit && SpinEnd == 0 && TowT0 < 0) { Frames--; HitEnd = now + 600; NextHit = now + 1000; }
        if (now < HitEnd)
        {
            Vector3 v = me.Velocity;
            me.Velocity = new Vector3(v.X * 0.86f, v.Y * 0.86f, v.Z);
            if (HitEnd - now > 480) Rect(0.5f, 0.5f, 1f, 1f, 255, 255, 255, 70);
            Text("FRAME  x" + (Frames + 1), 0.5f, 0.82f, 0.8f, 255, 60, 60);
        }
    }

    void Clear2()
    {
        try
        {
            EndCam(); GTA.UI.Screen.FadeIn(200);
            foreach (Tmp x in Temps) if (x.E.Exists()) x.E.Delete();
            foreach (Entity e in Deco) if (e.Exists()) e.Delete();
            ClearWheel();
            while (Mines.Count > 0) KillMine(0);
        }
        catch { }
        Mines.Clear(); MinesDirty = true; HasLast = false; FlipE = null; OilEnd = 0; SlipEnd = 0;
        Temps.Clear(); Deco.Clear(); Floor.Clear(); Broken.Clear(); BrokenPos.Clear(); lock (Q) Q.Clear();
        SpinEnd = 0; ShieldEnd = 0; TurboEnd = 0; TowT0 = -1; Frames = 0; HitEnd = 0; SlideEnd = 0; Boost = 0f; Decorated = false; Prev = null; Driver = null; DriverName = null; OwnedCar = null;
    }

    // الكيبورد ما بيعمل ولا تخريب (بس من صفحة HTML). النقطة / Del = رجوع لأول النزلة
    void TestKeys(object o, KeyEventArgs e)
    {
        if (!On) return;
        if (e.KeyCode == Keys.Decimal || e.KeyCode == Keys.Delete) { if (Menu == 0 && Picking == null) ToTop(); return; }
        if (e.KeyCode == Keys.F11) Probe();
    }
}
