using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

namespace Padel
{
    /// <summary>The three places to play. Builds the scenery in code and sets sky, light, fog and colour grading.
    /// Turn() swaps the ends: the surroundings rotate around the court while the near team stays near.</summary>
    public class Venue : MonoBehaviour
    {
        [Serializable] public class Parts { public Material sky, city, sea, prop, fx, trophy; public Shader hue, skyPicture; public GameObject arena, court; public Light sun, rim; public Volume volume; public ReflectionProbe probe; public Material crowd; }
        public Parts parts; public const int Arena = 0, Roof = 1, Beach = 2;
        public static readonly string[] Names = { "Center Court", "Tel Aviv Rooftop", "Beach Club" };
        public static readonly string[] About = { "An evening match in a full arena", "Sunset over the sea and the city", "Daylight, sand and palm trees" };
        readonly GameObject[] roots = new GameObject[3]; int now = -1; bool turned; Material sky; Renderer[] turf; Material turfMat; Texture turfTex; readonly RenderTexture[] turfs = new RenderTexture[3]; Light[] floods; float[] floodPower; ColorAdjustments grade; Bloom bloom; DepthOfField dof; Vignette vig; WhiteBalance white; Renderer floor; Vector3 sunDir; Material fans; Transform screen;
        public int Now => now; public bool Turned => turned; public Color Dust { get; private set; }

        void Awake()
        {
            sky = new Material(parts.sky); RenderSettings.skybox = sky; var p = parts.volume.profile;
            if (!p.TryGet(out grade)) grade = p.Add<ColorAdjustments>(true); if (!p.TryGet(out bloom)) bloom = p.Add<Bloom>(true); if (!p.TryGet(out vig)) vig = p.Add<Vignette>(true); if (!p.TryGet(out dof)) dof = p.Add<DepthOfField>(true); dof.mode.Override(DepthOfFieldMode.Off); if (!p.TryGet(out white)) white = p.Add<WhiteBalance>(true);
            foreach (var r in parts.court.GetComponentsInChildren<Renderer>()) if (r.sharedMaterial && r.sharedMaterial.name.Contains("Turf_Blue")) { turfMat = r.material; turfTex = turfMat.GetTexture("baseColorTexture"); }
            var fl = GameObject.Find("Floodlights"); floods = fl ? fl.GetComponentsInChildren<Light>() : new Light[0]; floodPower = Array.ConvertAll(floods, l => l.intensity);
            foreach (var r in parts.arena.GetComponentsInChildren<Renderer>()) if (r.name.Contains("Floor")) floor = r; fans = parts.crowd;
        }

        public Material Prop(int pattern, float gloss, Color tint, float glow = 4, float sway = 0, bool both = false) { var m = new Material(parts.prop); m.SetFloat("_Pattern", pattern); m.SetFloat("_Gloss", gloss); m.SetColor("_Color", tint); m.SetFloat("_Glow", glow); m.SetFloat("_Sway", sway); m.SetFloat("_Cull", both ? 0 : 2); return m; }

        /// <summary>Recolours a texture: pixels around the source hue take the new hue.</summary>
        public RenderTexture Hue(Texture src, float from, float width, float hue, float sat, float val)
        {
            var m = new Material(parts.hue); m.SetFloat("_From", from); m.SetFloat("_Width", width); m.SetFloat("_Hue", hue); m.SetFloat("_Sat", sat); m.SetFloat("_Val", val);
            var rt = new RenderTexture(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = false, wrapMode = src.wrapMode, filterMode = FilterMode.Trilinear, anisoLevel = 8 }; Graphics.Blit(src, rt, m); rt.GenerateMips(); Destroy(m); return rt;
        }

        public void Set(int k)
        {
            if (k == now) return; now = k; for (int i = 0; i < 3; i++) if (roots[i]) roots[i].SetActive(i == k);
            if (!roots[k]) { roots[k] = new GameObject("Venue " + k); roots[k].transform.SetParent(transform, false); if (k == Arena) BuildArena(roots[k].transform); else if (k == Roof) BuildRoof(roots[k].transform); else BuildBeach(roots[k].transform); Beside(roots[k].transform); Life.Fill(roots[k].transform, k, parts.fx); }
            floor.enabled = k == Arena; Look(k); Turn(turned);
            if (turfMat) { if (k > 0 && !turfs[k]) turfs[k] = k == Roof ? Hue(turfTex, .60f, .14f, .70f, .50f, .80f) : Hue(turfTex, .60f, .14f, .045f, .66f, 1.0f); turfMat.SetTexture("baseColorTexture", k == 0 ? turfTex : turfs[k]); }
            Dust = k == Arena ? new Color(.55f, .68f, .88f) : k == Roof ? new Color(.78f, .62f, .74f) : new Color(.90f, .74f, .54f);
        }

        /// <summary>What stands beside every court: benches with bags and bottles, the baskets with balls and the umpire's chair.</summary>
        void Beside(Transform root)
        {
            var m = Prop(0, .45f, Color.white, 0); void Put(string what, float x, float z, float yaw) { var mesh = Kit.Get(what); if (!mesh) return; var g = new GameObject(what); g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(x, 0, z); g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m; }
            foreach (int s in new[] { -1, 1 }) { Put("bench", s * SideX, s * 5.6f, s * -90); Put("bench", s * SideX, s * -5.6f, s * -90); Put("cart", s * (SideX - .1f), s * 7.4f, 20); }
            Put("chair", -SideX - .2f, 0, 90);
        }
        const float SideX = 7.9f;

        public void Turn(bool on)
        {
            turned = on; var q = Quaternion.Euler(0, on ? 180 : 0, 0); if (now >= 0) roots[now].transform.localRotation = q; var d = q * sunDir; parts.sun.transform.rotation = Quaternion.LookRotation(-d); sky.SetVector("_SunDir", q * skySun); if (now == Roof || now == Beach) foreach (var r in roots[now].GetComponentsInChildren<Renderer>()) if (r.sharedMaterial.HasProperty("_SunDir")) r.sharedMaterial.SetVector("_SunDir", q * skySun);
            PaintSky(); if (Profile.Slim) return; if (reflecting != null) StopCoroutine(reflecting); reflecting = StartCoroutine(Reflect());
        }
        RenderTexture painted;
        /// <summary>Phone and browser: clouds, sun and stars are worked out once per place and side, not again for every picture.</summary>
        void PaintSky()
        {
            if (!sky.IsKeywordEnabled("_PAINTED")) return; if (!painted) { painted = new RenderTexture(2048, 512, 0, SystemInfo.IsFormatSupported(UnityEngine.Experimental.Rendering.GraphicsFormat.B10G11R11_UFloatPack32, UnityEngine.Experimental.Rendering.GraphicsFormatUsage.Render) ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGB32) { name = "Sky", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; sky.SetTexture("_SkyMap", painted); }
            var m = new Material(parts.skyPicture); m.CopyPropertiesFromMaterial(sky); Graphics.Blit(null, painted, m, 0); Destroy(m);
        }
        void LateUpdate() { if (painted && !painted.IsCreated() && now >= 0) PaintSky(); }      // a phone may throw the picture away while the game is in the background
        Coroutine reflecting;
        /// <summary>Lighter work on the finished picture, for 4K at a steady 60.</summary>
        public void Lean(bool on)
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u) foreach (var d in u.rendererDataList) if (d) foreach (var f in d.rendererFeatures) if (f && f.GetType().Name == "ScreenSpaceAmbientOcclusion")
            {   // corner shading at half size; the setting has no public door
                const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; var o = f.GetType().GetField("m_Settings", any)?.GetValue(f); o?.GetType().GetField("Downsample", any)?.SetValue(o, on);
            }
            if (!bloom) return; bloom.downscale.Override(on ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half); bloom.highQualityFiltering.Override(!on);
        }
        /// <summary>Takes the picture that shiny surfaces reflect. A request during a running one is dropped, so it is asked for again afterwards; otherwise the hall reflects the beach.</summary>
        System.Collections.IEnumerator Reflect()
        {
            if (!Application.isMobilePlatform && !Profile.Web) { QualitySettings.realtimeReflectionProbes = true; parts.probe.boxProjection = true; }   // off in the quality levels: without it everything shiny shows a grey default sky
            for (int k = 0; k < 2; k++) { yield return null; int id = parts.probe.RenderProbe(); for (int i = 0; i < 60 && !parts.probe.IsFinishedRendering(id); i++) yield return null; }
        }
        Vector3 skySun;
        static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);

        void Look(int k)
        {
            void Sky(Color top, Color mid, Color low, Color ground, Color sun, float size, float glow, float cloud, Color lit, Color dark, float stars) { sky.SetColor("_Top", top); sky.SetColor("_Mid", mid); sky.SetColor("_Low", low); sky.SetColor("_Ground", ground); sky.SetColor("_SunColor", sun); sky.SetFloat("_SunSize", size); sky.SetFloat("_Glow", glow); sky.SetFloat("_Cloud", cloud); sky.SetColor("_CloudLit", lit); sky.SetColor("_CloudDark", dark); sky.SetFloat("_Stars", stars); }
            void Amb(Color s, Color e, Color g) { RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = s; RenderSettings.ambientEquatorColor = e; RenderSettings.ambientGroundColor = g; }
            void Fog(Color c, float a, float b) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = c; RenderSettings.fogStartDistance = a; RenderSettings.fogEndDistance = b; }
            void Post(float ev, float contrast, float sat, float b, float th, float temp, float vi) { grade.postExposure.Override(ev); grade.contrast.Override(contrast); grade.saturation.Override(sat); bloom.intensity.Override(b); bloom.threshold.Override(th); white.temperature.Override(temp); vig.intensity.Override(vi); }
            var sun = parts.sun; var rim = parts.rim; float power = 1;
            if (k == Arena)
            {
                skySun = new Vector3(0, .5f, 1); sunDir = -(Quaternion.Euler(58, 28, 0) * Vector3.forward); sun.color = C(1, .97f, .93f); sun.intensity = 1.75f; sun.shadowStrength = .90f; rim.color = C(.55f, .74f, 1); rim.intensity = 1.15f; rim.transform.rotation = Quaternion.Euler(28, 200, 0);
                Sky(C(.004f, .007f, .016f), C(.006f, .011f, .024f), C(.010f, .018f, .034f), C(.004f, .006f, .012f), Color.black, .001f, 0, 0, Color.black, Color.black, 0); Amb(C(.36f, .41f, .52f), C(.27f, .31f, .39f), C(.14f, .18f, .27f)); Fog(C(.012f, .021f, .042f), 30, 95); Post(.16f, 22, 8, .55f, 1.05f, 0, .26f); fans.SetColor("_BaseColor", C(.40f, .43f, .52f));
            }
            else if (k == Roof)
            {
                skySun = new Vector3(-.34f, .085f, 1).normalized; sunDir = new Vector3(-.62f, .50f, .72f).normalized; sun.color = C(1, .79f, .57f); sun.intensity = 2.85f; sun.shadowStrength = .82f; rim.color = C(.56f, .62f, 1); rim.intensity = .75f; rim.transform.rotation = Quaternion.Euler(35, 40, 0); power = .55f;
                Sky(C(.075f, .16f, .40f), C(.42f, .36f, .56f), C(1.02f, .60f, .38f), C(.20f, .17f, .21f), C(1, .72f, .44f), .019f, .85f, .58f, C(1.0f, .64f, .50f), C(.36f, .31f, .48f), .12f); Amb(C(.40f, .43f, .64f), C(.44f, .39f, .46f), C(.21f, .19f, .24f)); Fog(C(.78f, .55f, .50f), 60, 700); Post(.08f, 20, 5, .50f, 1.1f, 0, .25f); fans.SetColor("_BaseColor", C(.80f, .62f, .60f));
            }
            else
            {
                skySun = new Vector3(.55f, .85f, .45f).normalized; sunDir = new Vector3(.45f, .95f, -.42f).normalized; sun.color = C(1, .95f, .86f); sun.intensity = 2.5f; sun.shadowStrength = .80f; rim.color = C(.62f, .80f, 1); rim.intensity = .45f; rim.transform.rotation = Quaternion.Euler(30, 190, 0); power = 0;
                Sky(C(.055f, .22f, .62f), C(.19f, .46f, .86f), C(.62f, .82f, .96f), C(.55f, .60f, .60f), C(1, .95f, .85f), .022f, .55f, .42f, C(1, 1, 1), C(.62f, .70f, .82f), 0); Amb(C(.46f, .60f, .84f), C(.51f, .55f, .61f), C(.36f, .31f, .25f)); Fog(C(.66f, .82f, .93f), 90, 1500); Post(-.12f, 17, 15, .32f, 1.25f, 2, .20f); fans.SetColor("_BaseColor", C(.98f, .96f, .92f));
            }
            if (Profile.Slim)
            {   // no lamps of their own there: sun and sky take over their part; the second light is worked out per corner
                bloom.intensity.Override(0); vig.intensity.Override(vig.intensity.value * .8f); float add = power * .55f; sun.intensity *= 1 + add * .55f; RenderSettings.ambientSkyColor *= 1 + add; RenderSettings.ambientEquatorColor *= 1 + add * .8f; RenderSettings.ambientGroundColor *= 1 + add * .5f;
                Shader.SetGlobalVector("_PadelRim", -rim.transform.forward); Shader.SetGlobalVector("_PadelRimCol", (Vector4)(rim.color.linear * rim.intensity)); rim.enabled = false;
            }
            for (int i = 0; i < floods.Length; i++) { floods[i].intensity = floodPower[i] * power; floods[i].enabled = power > 0; }
        }

        /// <summary>Blurs the background behind a close subject. Zero distance switches it off.</summary>
        public void Focus(float distance, float strength = 1)
        {
            if (Profile.Slim) distance = 0; if (distance <= 0) { if (dof.mode.value != DepthOfFieldMode.Off) dof.mode.Override(DepthOfFieldMode.Off); return; }
            dof.mode.Override(DepthOfFieldMode.Gaussian); dof.gaussianStart.Override(distance + .8f); dof.gaussianEnd.Override(distance + 9 / strength); dof.gaussianMaxRadius.Override(1.2f);
        }

        // ---------------------------------------------------------------- indoor arena, night
        void BuildArena(Transform root)
        {
            var k = new MeshKit(); var steel = C(.16f, .18f, .22f); var r = new Random(3);
            // roof trusses with lamp rows
            for (int i = -3; i <= 3; i++)
            {
                float z = i * 7f; k.Paint = steel; k.Box(new Vector3(0, 13.4f, z), new Vector3(52, .22f, .22f)); k.Box(new Vector3(0, 12.2f, z), new Vector3(52, .16f, .16f)); for (int j = -13; j < 13; j++) { var a = new Vector3(j * 2, 12.2f, z); var b = new Vector3(j * 2 + 2, 13.4f, z); if (j % 2 != 0) { a.y = 13.4f; b.y = 12.2f; } k.Tube(new[] { a, b }, .05f, .05f, 5); }
                foreach (var x in new[] { -9.5f, -6.8f, 6.8f, 9.5f }) { k.Paint = C(.06f, .06f, .08f); k.Box(new Vector3(x, 11.9f, z), new Vector3(1.0f, .30f, .6f)); k.Paint = C(1, .97f, .90f, 0); k.Box(new Vector3(x, 11.73f, z), new Vector3(.86f, .03f, .46f)); }
            }
            for (int s = -1; s <= 1; s += 2) { k.Paint = steel; k.Box(new Vector3(s * 9, 12.8f, 0), new Vector3(.2f, .2f, 48)); k.Paint = C(.030f, .042f, .070f); k.Box(new Vector3(s * 27, 6, 0), new Vector3(.6f, 14, 60)); k.Box(new Vector3(0, 6, s * 30), new Vector3(54, 14, .6f)); }
            k.Paint = C(.02f, .025f, .04f); k.At = Matrix4x4.TRS(new Vector3(0, 14, 0), Quaternion.Euler(180, 0, 0), Vector3.one); k.Box(Vector3.zero, new Vector3(54, .1f, 60)); k.At = Matrix4x4.identity;
            // light ribbons and upper tier behind the stands
            for (int s = -1; s <= 1; s += 2) { k.Paint = C(.10f, .13f, .19f); k.Box(new Vector3(s * 19.6f, 2.2f, 0), new Vector3(1.4f, 4.4f, 40)); k.Paint = C(.25f, .75f, 1f, .35f); k.Box(new Vector3(s * 18.87f, 3.55f, 0), new Vector3(.04f, .10f, 40)); k.Paint = C(.86f, .95f, .20f, .4f); k.Box(new Vector3(s * 18.87f, 3.95f, 0), new Vector3(.04f, .05f, 40)); }
            for (int s = -1; s <= 1; s += 2)
            {   // end walls: big screens and sponsor boards
                k.Paint = C(.04f, .05f, .07f); k.Box(new Vector3(0, 7.2f, s * 24), new Vector3(13.4f, 5.0f, .3f)); k.Paint = C(.03f, .045f, .08f); k.Box(new Vector3(0, 1.05f, s * 20), new Vector3(23.4f, 1.1f, .08f)); k.Paint = C(.84f, .95f, .18f, .45f); k.Box(new Vector3(0, 1.62f, s * 20), new Vector3(23.4f, .05f, .10f)); Sign(root, new Vector3(0, 7.4f, s * 23.8f), s, "PADEL PRO", 210, 1.9f); for (int i = -2; i <= 2; i++) Sign(root, new Vector3(i * 4.7f, 1.05f, s * 19.94f), s, i % 2 == 0 ? "PADEL PRO" : "VOLEA", 100, .72f);
                k.Paint = C(.045f, .058f, .088f); k.Box(new Vector3(0, 2.3f, s * 25.5f), new Vector3(50, 4.6f, 2)); k.Paint = C(.3f, .7f, 1, .4f); k.Box(new Vector3(0, 4.66f, s * 24.4f), new Vector3(50, .07f, .07f));
            }
            // phones and camera flashes in the dark
            for (int i = 0; i < 420; i++) { int s = r.Next(2) * 2 - 1; bool end = i % 3 == 0; float a = (float)r.NextDouble(), b = (float)r.NextDouble(); k.Paint = i % 5 == 0 ? C(.7f, .85f, 1, .2f) : C(1, .85f, .6f, .75f); var p = end ? new Vector3((a - .5f) * 48, 5.2f + b * 4.5f, s * (26.4f + b * 2)) : new Vector3(s * (20.6f + b * 4.5f), 4.6f + b * 4.2f, (a - .5f) * 46); k.Box(p, Vector3.one * (.03f + .03f * b)); }
            if (!Application.isMobilePlatform && !Profile.Web)
            {   // computers: a full upper ring with rows of seats and people, ribbed walls with thin light lines
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int q = 0; q < 7; q++) { float x = s * (20.95f + q * .8f), y = 4.72f + .55f * q; k.Paint = C(.055f, .065f, .09f); k.Box(new Vector3(x, y - .42f, 0), new Vector3(.8f, .55f, 44.5f)); k.Paint = q % 2 == 0 ? C(.05f, .10f, .24f) : C(.06f, .12f, .28f); for (int j = 0; j < 84; j++) k.Box(new Vector3(x + s * .30f, y + .30f, -21.5f + j * .52f), new Vector3(.05f, .46f, .44f)); }
                    for (int q = 0; q < 4; q++) { float z = s * (25.3f + q * .8f), y = 4.92f + .55f * q; k.Paint = C(.055f, .065f, .09f); k.Box(new Vector3(0, y - .42f, z), new Vector3(39, .55f, .8f)); k.Paint = C(.05f, .10f, .24f); for (int j = 0; j < 72; j++) k.Box(new Vector3(-19 + j * .52f, y + .30f, z + s * .30f), new Vector3(.44f, .46f, .05f)); }
                    for (int j = -11; j <= 11; j++) { k.Paint = C(.06f, .08f, .13f); k.Box(new Vector3(s * 26.55f, 9.8f, j * 2.6f), new Vector3(.35f, 6.6f, .5f)); k.Box(new Vector3(j * 2.4f, 9.8f, s * 29.55f), new Vector3(.5f, 6.6f, .35f)); if (j % 3 == 0) { k.Paint = C(.16f, .55f, 1, .22f); k.Box(new Vector3(s * 26.36f, 9.8f, j * 2.6f + 1.3f), new Vector3(.04f, 6.4f, .05f)); } }
                }
                for (int s = -1; s <= 1; s += 2) for (int q = 0; q < 5; q++) { float z = s * (21 + q * .72f), y = .55f + .6f * q; k.Paint = C(.05f, .06f, .085f); k.Box(new Vector3(0, y - .3f, z), new Vector3(39, .6f, .72f)); k.Paint = q % 2 == 0 ? C(.05f, .13f, .34f) : C(.06f, .16f, .40f); for (int j = 0; j < 72; j++) k.Box(new Vector3(-19 + j * .52f, y + .25f, z + s * .28f), new Vector3(.44f, .42f, .05f)); }
                for (int s = -1; s <= 1; s += 2) for (int e = -1; e <= 1; e += 2) for (int q = 0; q < 4; q++)
                {   // the stands at the sides reach to the corners
                    float x = s * (13.4f + q * .8f), y = .35f + .38f * q; k.Paint = C(.10f, .11f, .14f); k.Box(new Vector3(x, y * .5f, e * 14.45f), new Vector3(.8f, y, 9.5f)); k.Paint = q % 2 == 0 ? C(.05f, .16f, .42f) : C(.06f, .19f, .48f);
                    for (int j = 0; j < 17; j++) { float z = e * (10.3f + j * .52f); k.Box(new Vector3(x + s * .06f, y + .38f, z), new Vector3(.40f, .05f, .44f)); k.Box(new Vector3(x + s * .27f, y + .62f, z), new Vector3(.05f, .46f, .44f)); }
                }
                for (int s = -1; s <= 1; s += 2)
                {   // lit boards in front of them
                    k.Paint = C(.022f, .034f, .062f); k.Box(new Vector3(s * 12.62f, .46f, 0), new Vector3(.08f, .84f, 38)); k.Paint = C(.84f, .95f, .18f, .45f); k.Box(new Vector3(s * 12.62f, .90f, 0), new Vector3(.10f, .045f, 38)); k.Paint = C(.20f, .62f, 1, .40f); k.Box(new Vector3(s * 12.60f, .07f, 0), new Vector3(.10f, .035f, 38));
                    var turn = new GameObject("Side boards").transform; turn.SetParent(root, false); turn.localRotation = Quaternion.Euler(0, 90, 0); for (int i = -3; i <= 3; i++) Sign(turn, new Vector3(i * 5.2f, .47f, s * 12.55f), s, i % 2 == 0 ? "VOLEA" : "PADEL PRO", 100, .58f);
                }
                Crowd last = null; foreach (var c in FindObjectsByType<Crowd>(FindObjectsSortMode.None)) if (c.ring == 0) last = c;
                for (int q = 1; q < 3; q++) { var ring = new GameObject("Crowd ring " + q); ring.SetActive(false); ring.transform.SetParent(root, false); var people = ring.AddComponent<Crowd>(); people.ring = q; people.material = new Material(parts.crowd); people.material.SetColor("_BaseColor", q == 1 ? C(.17f, .20f, .28f) : C(.31f, .34f, .42f)); ring.SetActive(true); if (last) last.Join(people); last = people; }
            }
            k.Object("Hall", root, Prop(0, .35f, Color.white, 2.6f), false);
            var beams = new MeshKit(); for (int i = -2; i <= 2; i += 2) foreach (var x in new[] { -8.2f, 8.2f }) { beams.Paint = C(.62f, .78f, 1, .10f); var a = new Vector3(x, 11.6f, i * 7); var b = new Vector3(x * .35f, 0, i * 4); var sd = new Vector3(0, 0, 1); for (int j = 0; j < 2; j++) { var w = j == 0 ? sd : Vector3.right; int q = beams.Count; beams.Quad(b - w * 2.6f, b + w * 2.6f, a + w * .25f, a - w * .25f, Vector2.one); } }
            var bm = new Material(parts.fx); bm.SetFloat("_Shape", 3); bm.SetFloat("_Add", 1); beams.Object("Beams", root, bm, false);
        }

        /// <summary>Lit lettering on a wall, readable from the court.</summary>
        static void Sign(Transform root, Vector3 at, int side, string text, int size, float height)
        {
            var g = new GameObject("Sign", typeof(RectTransform)); g.transform.SetParent(root, false); var c = g.AddComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace; g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, side > 0 ? 0 : 180, 0); g.transform.localScale = Vector3.one * (height / size / 1.2f);
            Ui.Label(g.transform, text, size, new Color(.88f, .96f, .45f), TextAnchor.MiddleCenter, Vector2.one * .5f, Vector2.zero, new Vector2(size * 8, size * 1.4f), true);
        }

        // ---------------------------------------------------------------- roof terrace, sunset
        void BuildRoof(Transform root)
        {
            var r = new Random(11); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); const float street = -46; var white = C(.86f, .83f, .78f);
            var deck = new MeshKit { Paint = C(.50f, .36f, .25f) }; deck.Box(new Vector3(0, -.09f, 0), new Vector3(44, .16f, 46)); deck.Object("Deck", root, Prop(1, .28f, Color.white), false);
            var k = new MeshKit();
            for (int s = -1; s <= 1; s += 2)
            {   // parapet with glass rail, planters, light strip
                k.Paint = white; k.Box(new Vector3(s * 22, .35f, 0), new Vector3(.35f, .7f, 46)); k.Box(new Vector3(0, .35f, s * 23), new Vector3(44, .7f, .35f)); k.Paint = C(.2f, .2f, .22f); k.Box(new Vector3(s * 22, 1.25f, 0), new Vector3(.05f, .05f, 46)); k.Box(new Vector3(0, 1.25f, s * 23), new Vector3(44, .05f, .05f)); for (int i = -11; i <= 11; i++) { k.Box(new Vector3(s * 22, .95f, i * 2), new Vector3(.04f, .6f, .04f)); k.Box(new Vector3(i * 2, .95f, s * 23), new Vector3(.04f, .6f, .04f)); }
                k.Paint = C(1, .72f, .38f, .2f); k.Box(new Vector3(0, .05f, s * 22.7f), new Vector3(43, .04f, .06f));
                for (int i = 0; i < 3; i++) { k.Planter(new Vector3(-14 + i * 14, 0, s * 21.6f), new Vector3(4.5f, .65f, 1.1f), r); }
                foreach (var z in new[] { -19f, 19f }) k.Palm(new Vector3(s * 19.5f, 0, z), R(5, 6.5f), R(.3f, 1), r); k.Palm(new Vector3(s * 7.8f, 0, 21.2f), R(4.4f, 5.4f), .5f, r); k.Palm(new Vector3(s * 7.8f, 0, -21.2f), R(4.4f, 5.4f), .5f, r);
            }
            // bar and lounge beyond the far end, water tanks and solar boilers behind the other one
            foreach (var s in new[] { 1, -1 })
            {
                k.Paint = C(.30f, .22f, .17f); k.Box(new Vector3(-13.5f, .55f, s * 17.5f), new Vector3(5.5f, 1.1f, .8f)); k.Paint = C(.92f, .88f, .80f); k.Box(new Vector3(-13.5f, 1.13f, s * 17.5f), new Vector3(5.8f, .06f, 1.0f)); k.Paint = C(.24f, .18f, .14f); foreach (var x in new[] { -16.4f, -10.6f }) foreach (var z in new[] { 16.4f, 20f }) k.Box(new Vector3(x, 1.5f, s * z), new Vector3(.12f, 3, .12f)); for (int i = 0; i < 16; i++) k.Box(new Vector3(-16.6f + i * .41f, 3.05f, s * 18.2f), new Vector3(.10f, .08f, 4.2f));
                for (int i = 0; i < 6; i++) { k.Paint = C(1, .70f, .32f, .1f); k.Lathe(new Vector3(-16 + i, 2.35f, s * 17.5f), 8, new Vector2(.02f, -.12f), new Vector2(.09f, 0), new Vector2(.02f, .12f)); }
                for (int i = 0; i < 3; i++) { k.Paint = C(.30f, .33f, .42f); k.Box(new Vector3(11 + i * 2.6f, .25f, s * 19.6f), new Vector3(2.0f, .5f, .9f)); k.Box(new Vector3(11 + i * 2.6f, .65f, s * 19.95f), new Vector3(2.0f, .5f, .25f)); } k.Paint = C(.36f, .26f, .18f); k.Box(new Vector3(13.6f, .22f, s * 18), new Vector3(1.6f, .44f, .8f));
                k.Umbrella(new Vector3(16.8f, 0, s * 17.8f), 1.5f, C(.86f, .42f, .24f));
            }
            // strings of bulbs between masts
            var masts = new[] { new Vector3(-17.5f, 0, -15), new Vector3(-17.5f, 0, 15), new Vector3(17.5f, 0, 15), new Vector3(17.5f, 0, -15) }; foreach (var m in masts) { k.Paint = C(.10f, .10f, .12f); k.Lathe(m, 8, new Vector2(.06f, 0), new Vector2(.05f, 6.6f)); }
            void Cable(Vector3 a, Vector3 b, float sag, int n) { var p = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { float f = i / (float)n; p[i] = Vector3.Lerp(a, b, f) + Vector3.down * (sag * 4 * f * (1 - f)); } k.Paint = C(.05f, .05f, .05f); k.Tube(p, .012f, .012f, 4); k.Paint = C(1, .72f, .36f, 0); for (int i = 1; i < n; i++) k.Lathe(p[i] + Vector3.down * .10f, 6, new Vector2(.01f, -.07f), new Vector2(.055f, 0), new Vector2(.02f, .07f)); }
            for (int i = 0; i < 4; i++) { var a = masts[i] + Vector3.up * 6.5f; var b = masts[(i + 1) % 4] + Vector3.up * 6.5f; Cable(a, b, 1.0f, i % 2 == 0 ? 34 : 40); }
            k.Object("Terrace", root, Prop(0, .22f, Color.white, 5, .35f, true));

            // the city: low white blocks towards the sea, glass towers on both sides
            var c = new MeshKit(); int made = 0; void House(float x, float z, float w, float d, float top, bool tower)
            {
                made++; float seed = tower ? R(.005f, .30f) : R(.31f, .60f); for (int tr = 0; tr < 60; tr++) { bool t = Mathf.Repeat(seed * 97 * .37f, 1) > .55f; if (t == tower) break; seed = R(.01f, .99f); }
                var wall = tower ? Color.Lerp(C(.42f, .48f, .56f), C(.72f, .70f, .68f), R(0, 1)) : Color.Lerp(C(.90f, .86f, .78f), C(.72f, .64f, .56f), R(0, 1) * R(0, 1) * 1.6f); wall.a = seed; c.Paint = wall; float yaw = R(-6, 6); c.Box(new Vector3(x, (street + top) * .5f, z), new Vector3(w, top - street, d), true, yaw);
                if (tower) { c.Box(new Vector3(x, top + 1.8f, z), new Vector3(w * .55f, 3.6f, d * .55f), true, yaw); } else for (int i = r.Next(4); i > 0; i--) { c.Paint = C(.80f, .80f, .80f, .36f); c.Box(new Vector3(x + R(-.35f, .35f) * w, top + .7f, z + R(-.35f, .35f) * d), new Vector3(1.6f, 1.4f, 1.1f), false, yaw); }
            }
            for (int gx = -17; gx <= 17; gx++) for (int gz = -14; gz <= 17; gz++)
            {
                float x = gx * 27 + R(-4, 4), z = gz * 27 + R(-4, 4); if (Mathf.Abs(x) < 38 && Mathf.Abs(z) < 40 || z > 440 + 20 * Mathf.Sin(x * .01f) || Mathf.Abs(gx) % 6 == 3 || Mathf.Abs(gz) % 7 == 4) continue; float side = Mathf.Abs(x), near = new Vector2(x, z).magnitude;
                bool tower = z < 330 && R(0, 1) < (side > 110 ? .11f : z < 0 ? .05f : 0f); float top = tower ? R(2, 60) * (side > 170 || z < -120 ? 1 : .5f) : street + R(13, 27); if (near < 90 && !tower) top = Mathf.Min(top, -16); House(x, z, tower ? R(15, 24) : R(15, 22), tower ? R(15, 24) : R(15, 22), top, tower);
            }
            House(-105, 330, 34, 20, 26, true); House(-52, 372, 42, 18, 12, true); House(96, 356, 30, 22, 34, true); House(150, 300, 24, 24, 62, true); House(-172, 262, 26, 26, 74, true);
            var cm = new Material(parts.city); cm.SetColor("_Haze", C(.96f, .56f, .40f)); cm.SetFloat("_HazeFar", 620); cm.SetColor("_Sun", C(1.15f, .62f, .36f)); cm.SetColor("_Shade", C(.36f, .32f, .46f)); cm.SetFloat("_Lights", .13f); cm.SetColor("_LightColor0a", C(1.5f, .92f, .45f)); cm.SetColor("_Glass", C(.16f, .17f, .26f)); c.Object("City", root, cm, false);
            var g = new MeshKit { Paint = C(.24f, .22f, .24f) }; g.Box(new Vector3(0, street - .5f, 0), new Vector3(1000, 1, 960)); for (int i = 0; i < 900; i++) { float x = R(-420, 420), z = R(-360, 440); if (Mathf.Abs(x) < 24 && Mathf.Abs(z) < 26) continue; float w = R(3, 6.5f); g.Paint = Color.Lerp(C(.11f, .17f, .09f), C(.25f, .27f, .12f), R(0, 1)); g.Lathe(new Vector3(x, street, z), 6, new Vector2(w * .3f, 2), new Vector2(w, 5), new Vector2(w * .75f, 8.5f), new Vector2(0, 10)); }
            g.Paint = C(.82f, .66f, .48f); g.Box(new Vector3(0, street - .3f, 500), new Vector3(1600, 1, 60)); g.Object("Streets", root, Prop(4, .1f, Color.white), false); Sea(root, 528, street - .2f, C(.05f, .09f, .17f), C(1.0f, .56f, .40f), C(1, .55f, .26f), C(1.0f, .54f, .32f), 2600);
        }

        void Sea(Transform root, float from, float y, Color deep, Color refl, Color sun, Color haze, float far)
        {
            var s = new MeshKit(); float z = from; for (int i = 0; i < 14; i++) { float n = z + 40 * Mathf.Pow(1.5f, i); s.Quad(new Vector3(-6000, y, z), new Vector3(-6000, y, n), new Vector3(6000, y, n), new Vector3(6000, y, z), Vector2.zero); z = n; }
            var m = new Material(parts.sea); m.SetColor("_Deep", deep); m.SetColor("_Sky", refl); m.SetColor("_SunColor", sun); m.SetColor("_Haze", haze); m.SetFloat("_HazeFar", far); s.Object("Sea", root, m, false);
        }

        // ---------------------------------------------------------------- beach club, noon
        void BuildBeach(Transform root)
        {
            var r = new Random(21); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); var sand = new MeshKit { Paint = C(.86f, .74f, .56f) };
            const int nx = 44, nz = 34; float Y(float x, float z) { float o = Mathf.Max(Mathf.Abs(x) - 21, Mathf.Abs(z) - 19); return o < 0 ? -.12f : -.10f + Mathf.Clamp01(o / 8) * (Mathf.PerlinNoise(x * .07f + 9, z * .07f + 4) * 1.1f - .28f) - Mathf.Clamp01((z - 44) / 26) * 2.4f; }
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float x0 = -154 + i * 7, z0 = -150 + j * 7, x1 = x0 + 7, z1 = z0 + 7; sand.Quad(new Vector3(x0, Y(x0, z0), z0), new Vector3(x0, Y(x0, z1), z1), new Vector3(x1, Y(x1, z1), z1), new Vector3(x1, Y(x1, z0), z0), Vector2.zero); }
            sand.Object("Sand", root, Prop(3, .04f, Color.white), false); var deck = new MeshKit { Paint = C(.74f, .60f, .44f) }; deck.Box(new Vector3(0, -.09f, 0), new Vector3(40, .16f, 36)); deck.Object("Boardwalk", root, Prop(1, .18f, Color.white), false);
            var k = new MeshKit(); var cloth = new[] { C(.93f, .42f, .24f), C(.14f, .55f, .66f), C(.95f, .74f, .22f), C(.90f, .32f, .46f) };
            for (int i = 0; i < 26; i++) { int s = i % 2 * 2 - 1; float x = s * R(24, 60), z = R(-40, 46); k.Palm(new Vector3(x, Y(x, z) - .1f, z), R(5.5f, 9.5f), R(.5f, 2.2f), r); }
            for (int i = 0; i < 7; i++) { float x = -18 + i * 6; if (i != 3) k.Palm(new Vector3(x, -.1f, 20.5f + R(0, 2.5f)), R(5, 7.5f), R(.3f, 1.4f), r); k.Palm(new Vector3(x + 1, -.1f, -21 - R(0, 3)), R(5, 7.5f), R(.3f, 1.4f), r); }
            for (int i = 0; i < 9; i++) for (int j = 0; j < 2; j++) { float x = -32 + i * 8 + R(-.6f, .6f), z = 29 + j * 8 + R(-.5f, .5f); var p = new Vector3(x, Y(x, z), z); var col = cloth[(i + j) % 4]; k.Umbrella(p, 1.6f, col); k.Lounger(p + new Vector3(-1, 0, .1f), 180 + R(-6, 6), C(.95f, .93f, .88f)); k.Lounger(p + new Vector3(1, 0, -.1f), 180 + R(-6, 6), col); }
            foreach (var s in new[] { 1, -1 })
            {   // beach hut, flags, surf boards and low hedges
                k.Paint = C(.62f, .45f, .28f); k.Box(new Vector3(-24.5f, 1.35f, s * 22), new Vector3(6, 2.7f, 4)); k.Paint = C(.20f, .14f, .10f); k.Box(new Vector3(-24.5f, 1.5f, s * 19.96f), new Vector3(4.4f, 1.3f, .06f)); k.Paint = C(.80f, .66f, .40f); for (int i = 0; i < 5; i++) k.Lathe(new Vector3(-24.5f, 2.6f + i * .36f, s * 22), 14, new Vector2(4.6f - i * .85f, 0), new Vector2(3.7f - i * .85f, .55f)); k.Paint = C(.95f, .95f, .92f); k.Box(new Vector3(-24.5f, 2.35f, s * 19.7f), new Vector3(5, .5f, .06f));
                for (int i = 0; i < 5; i++) { k.Paint = cloth[i % 4]; k.At = Matrix4x4.TRS(new Vector3(-19.6f + i * .75f, 1.15f, s * 20.4f), Quaternion.Euler(-10 * s, 0, 0), new Vector3(.30f, 1.25f, .05f)); k.Lathe(Vector3.zero, 12, new Vector2(.05f, -1), new Vector2(.75f, -.7f), new Vector2(1, 0), new Vector2(.7f, .7f), new Vector2(.05f, 1)); k.At = Matrix4x4.identity; }
                for (int i = 0; i < 7; i++) { float x = -15 + i * 5; k.Paint = C(.92f, .92f, .92f); k.Lathe(new Vector3(x, 0, s * 19.3f), 6, new Vector2(.03f, 0), new Vector2(.03f, 4.6f)); k.Paint = cloth[i % 4]; for (int j = 0; j < 4; j++) { float a = j * .28f, b = a + .28f; k.Quad(new Vector3(x + a, 3.0f, s * 19.3f), new Vector3(x + b, 3.0f, s * 19.3f), new Vector3(x + b, 4.55f, s * 19.3f), new Vector3(x + a, 4.55f, s * 19.3f), Vector2.one, new Vector4(.4f * j + .01f, .4f * j + .4f, .4f * j + .4f, .4f * j)); } }
                for (int i = 0; i < 4; i++) k.Planter(new Vector3(-16.5f + i * 11, 0, s * 18.8f), new Vector3(4, .5f, .9f), r);
            }
            k.Object("Club", root, Prop(0, .12f, Color.white, 2, .22f, true));
            // sails and a headland far away
            var f = new MeshKit(); for (int i = 0; i < 9; i++) { float x = R(-330, 330), z = R(180, 520); f.Paint = C(.96f, .97f, .98f); f.Quad(new Vector3(x, -1, z), new Vector3(x, 13, z), new Vector3(x, 13, z), new Vector3(x + 6, 0, z), Vector2.zero); f.Quad(new Vector3(x - .4f, -1, z), new Vector3(x - 4, 0, z), new Vector3(x - .4f, 11, z), new Vector3(x - .4f, 11, z), Vector2.zero); f.Paint = C(.30f, .20f, .16f); f.Box(new Vector3(x, -1.7f, z), new Vector3(9, 1.2f, 2)); }
            for (int i = 0; i < 40; i++) { float a = i / 39f; f.Paint = Color.Lerp(C(.40f, .47f, .50f), C(.55f, .62f, .66f), a); f.Lathe(new Vector3(-820 + i * 15, -8, 620 + i * 9), 7, new Vector2(60 * (1 - a) + 12, 0), new Vector2(40 * (1 - a) + 6, 36 * (1 - a) + 5), new Vector2(0, 52 * (1 - a) + 7)); }
            var fm = Prop(0, 0, Color.white, 1, 0, true); f.Object("Sails", root, fm, false); Sea(root, 58, -1.25f, C(.02f, .24f, .34f), C(.50f, .72f, .90f), C(1, .95f, .85f), C(.68f, .85f, .95f), 1500);
            var foam = new MeshKit(); for (int l = 0; l < 3; l++) for (int i = 0; i < 80; i++) { float x0 = -200 + i * 5, x1 = x0 + 5; float Z(float x) => 57.5f + l * 4.5f + Mathf.Sin(x * .06f + l * 2) * 1.6f + Mathf.Sin(x * .21f + l) * .5f; foam.Paint = C(1, 1, 1, .75f - l * .2f); foam.Quad(new Vector3(x0, -1.18f, Z(x0)), new Vector3(x0, -1.18f, Z(x0) + .9f), new Vector3(x1, -1.18f, Z(x1) + .9f), new Vector3(x1, -1.18f, Z(x1)), Vector2.zero); } var wm = new Material(parts.fx); wm.SetFloat("_Shape", 2); foam.Object("Foam", root, wm, false);
        }
    }
}
