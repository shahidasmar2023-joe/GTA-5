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
    void Run(Dictionary<string, string> c)
    {
        string a = Get(c, "a");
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
            case "pol_on": if (!PolOn) PolToggle(); break;
            case "pol_off": if (PolOn) PolToggle(); break;
            case "pol_cop": if (PolOn) PSummon(0); break;
            case "pol_swat": if (PolOn) PSummon(1); break;
            case "pol_heli": if (PolOn) PSummon(2); break;
            case "pol_gang": if (PolOn) PAddZone(Get(c, "u") != "" ? Get(c, "u") : null, true); break;
            case "pol_boost": if (PolOn) PBoostOwner(Get(c, "u"), N(c, 1)); break;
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
            default: if (a.StartsWith("flag_")) DoFlag(a.Substring(5), c); else Sub("?? " + a); break;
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
                Txt("MENU:   MOUNTAIN  /  PARKOUR  /  RACE", 0.5f, 0.505f, 0.55f, 255, 255, 255);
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
        RKeys(e);
        if (MenuOn) { try { MenuKey(e); } catch (Exception ex) { PolErr("MENU", ex); } return; }
        if (e.KeyCode == Keys.F6) { MenuOn = true; return; }
        if (PolOn && RS == 0) { try { PolKey(e); } catch (Exception ex) { PolErr("POLICE", ex); } }
        if (e.KeyCode == Keys.F7 && RS == 0) { RA = P.Position; RH = P.Heading; RSave(); Sub("~g~Race start line saved here (face the direction of the race)"); }
        else if (e.KeyCode == Keys.F11) { Dictionary<string, string> c = new Dictionary<string, string>(); c["a"] = "mt_start"; c["t"] = "20"; Run(c); }
        else if (e.KeyCode == Keys.F9) Sub("~y~F9 disabled: the summit circle is fixed. Use F10 to save your respawn point");
        else if (e.KeyCode == Keys.F10) { Spawn = P.Position; HasSpawn = true; SaveSpawn(); Sub("~g~Respawn point saved here"); }
    }

    // ---------------- أزرار W/A/S/D من التيك توك ----------------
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
        bool was = InPk();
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
        if (!InPk()) { PkHome = P.Position; PkHomeSet = true; PkMtWas = MtOn; }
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
    class FlagCar { public Vehicle V; public string Cc; public int Side; public DateTime Until, Born = DateTime.Now; public bool Painted; }
    readonly List<FlagCar> FlagCars = new List<FlagCar>();
    readonly Dictionary<string, string[]> FlagFr = new Dictionary<string, string[]>();
    readonly HashSet<string> FlagBusy = new HashSet<string>();
    readonly object FGL = new object();
    const int FFR = 12;
    static readonly DateTime T0 = DateTime.Now;

    // بيعمل 12 فريم للعلم وهو يرفرف (صور شفافة بدقة عالية) من صورة العلم الأصلية
    static void MakeFrames(Bitmap src, string cc, string dir, string[] outp)
    {
        int fw = 480, fh = Math.Max(120, (int)(480f * src.Height / src.Width));
        int cw = fw, ch = (int)(fh * 1.3f);
        int strips = 120; float sw = (float)src.Width / strips, dw = (float)fw / strips;
        using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
        {
            ia.SetWrapMode(WrapMode.TileFlipXY);
            for (int k = 0; k < FFR; k++)
            {
                string fn = Path.Combine(dir, "fw_" + cc + "_" + k + ".png");
                using (Bitmap bm = new Bitmap(cw, ch, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(bm))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    float ph = k * (float)(2.0 * Math.PI / FFR);
                    for (int s = 0; s < strips; s++)
                    {
                        float u = (float)s / strips;
                        double w1 = ph - u * 7.0;
                        float amp = fh * (0.015f + 0.075f * u);
                        float dy = (float)(Math.Sin(w1) * amp);
                        float sl = (float)Math.Cos(w1);
                        float hh = fh * (1f - 0.05f * u * Math.Abs(sl));
                        int x0 = (int)(s * dw), x1 = (int)((s + 1) * dw);
                        int y0 = (int)((ch - hh) / 2f + dy), hi = (int)hh;
                        g.DrawImage(src, new Rectangle(x0, y0, x1 - x0 + 1, hi), s * sw, 0f, sw, (float)src.Height, GraphicsUnit.Pixel, ia);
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
                string[] fr = new string[FFR];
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
        cc = Clean(cc).ToLower();
        RequestFlag(cc);
        string[] pool = R.Next(3) == 0 ? Cars : ModCars;
        Vehicle n = GiveCar(pool);
        if (n == null) return;
        Tag(n, c, 2.6f);
        FlagCar f = new FlagCar(); f.V = n; f.Cc = cc; f.Side = R.Next(2) == 0 ? 1 : -1; f.Until = DateTime.Now.AddSeconds(Du(c, 90));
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
        float sd = f.Side;
        Vector3 bp = new Vector3(0.80f * sd, -0.30f, 0.65f), tp = new Vector3(1.30f * sd, -0.55f, 3.10f);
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
        // العلم: صورة عالية الدقة (فريم من 12) مثبّتة على الخشبة
        if (fr == null) return;
        float s0 = pl - 0.30f, hf = 1.25f;
        float sx0, sy0, sx1, sy1;
        if (!Proj(o + Wl(ex, ey, ez, bp + d * s0), out sx0, out sy0)) return;
        if (!Proj(o + Wl(ex, ey, ez, bp + d * (s0 - hf)), out sx1, out sy1)) return;
        float hN = Math.Abs(sy1 - sy0);
        if (hN < 0.01f) return;
        float tot = hN * 1.3f;
        int k2 = (int)(t * 10.0) % FFR;
        float asp = 480f / (float)Math.Max(120, (int)(480f * 2f / 3f));
        DrawSpr(fr[k2], sx0, sy0 - hN * 0.15f, tot, FlagAsp(fr[k2]), f.Side < 0);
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
        if (RS == 0) { Sub("~y~Race is off (F6 then 3)"); return; }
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
    const int MRows = 11;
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
        int dg = KeyDigit(k);
        if (dg >= 1 && dg <= 3) { MSel = dg - 1; MenuDo(MSel); return; }
        if (k == Keys.Up) MSel = (MSel + MRows - 1) % MRows;
        else if (k == Keys.Down) MSel = (MSel + 1) % MRows;
        else if (k == Keys.Left) MenuAdj(-1);
        else if (k == Keys.Right) MenuAdj(1);
        else if (k == Keys.Return) MenuDo(MSel);
    }
    void MenuAdj(int d)
    {
        if (MSel == 0) MtIdx = (MtIdx + MtOpts.Length + d) % MtOpts.Length;
        else if (MSel == 2) RLaps = Math.Max(1, Math.Min(10, RLaps + d));
        else if (MSel == 3) { WxMode = (WxMode + 5 + d) % 5; if (WxMode != 0) MountainLook(); else MorningOff(); SaveLook(); }
        else if (MSel == 4) { int i = CharIdx(); SwitchChar(i < 0 ? 0 : (i + 3 + d) % 3); }
        else if (MSel == 5) RandomClothes();
        else if (MSel == 6) SetHp(HpShown() + 100 * d);
        else if (MSel == 7) { int i = Array.IndexOf(GiftHpOpts, GiftHp); if (i < 0) i = 6; GiftHp = GiftHpOpts[Math.Max(0, Math.Min(GiftHpOpts.Length - 1, i + d))]; SaveLook(); }
        else if (MSel == 8) ToggleFast();
        else if (MSel == 9) { Lang = 1 - Lang; SaveLook(); }
    }
    void MenuDo(int row)
    {
        if (row == 0)
        {
            MenuOn = false; RStop(); ExitParkour(); ModeChosen = true;
            int m = MtOpts[MtIdx];
            if (m == 0) { MtOn = false; Sub("~y~Mountain timer OFF"); }
            else { Dictionary<string, string> c = new Dictionary<string, string>(); c["a"] = "mt_start"; c["t"] = m.ToString(); Run(c); }
        }
        else if (row == 1) { MenuOn = false; RStop(); if (InPk()) ExitParkour(); else { ModeChosen = true; StartParkour(); } }
        else if (row == 2) { MenuOn = false; ExitParkour(); ModeChosen = true; REnter(); }
        else if (row < 10) MenuAdj(1);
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
        string[] names = { "MOUNTAIN", "PARKOUR", "AIRPORT RACE", "WEATHER", "CHARACTER", "CLOTHES", "HEALTH (HP)", "GIFT HP +", "SPEED + JUMP", "LANGUAGE", "CLOSE" };
        string[] arNames = { "الجبل", "الباركور", "سباق المطار", "الطقس", "الشخصية", "الملابس", "الدم", "زيادة الهدية", "السرعة والنطة", "اللغة", "إغلاق" };
        bool ar = Lang == 1, inPk = InPk();
        string[] vals = { "< " + (m == 0 ? "OFF" : m + " min") + " >", inPk ? "EXIT" : "PLAY", "< " + RLaps + " laps >", "< " + WxEn[WxMode] + " >",
            "< " + (ci < 0 ? "?" : CharNames[ci]) + " >", "CHANGE", "< " + HpShown() + " >", "< +" + GiftHp + " >", FastOn ? "ON" : "OFF", "< ENGLISH >", "" };
        string[] arVals = { null, inPk ? "خروج" : "إلعب", null, WxAr[WxMode], null, "غيّر", null, null, FastOn ? "شغّال" : "مطفي", "عربي", null };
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
