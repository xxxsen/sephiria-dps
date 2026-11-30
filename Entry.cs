using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using Mirror;

namespace Sendev.SephiriaDps
{
    public sealed class Entry : WorkshopModBase
    {
        private GameObject root;
        private Overlay hud;
        protected override void OnModLoaded()
        {
            HorayModAPI.OnStartGameClientside += StartGame;
            HorayModAPI.OnStartSessionClientside += StartSession;
            HorayModAPI.OnTitleMenuReady += ReturnToTitle;
            HorayModAPI.OnPlayerAvatarSpawnedClientside += Spawn;
            StartGame();
            Debug.Log("[SephiriaDps] Loaded 0.1.8 (read-only)");
        }
        private void StartGame()
        {
            if (root) return;
            root = new GameObject("Sendev.SephiriaDps", typeof(RectTransform));
            UnityEngine.Object.DontDestroyOnLoad(root);
            hud = root.AddComponent<Overlay>();
        }
        private void StartSession(bool _) { if(hud) hud.Clear(); }
        private void ReturnToTitle(UI_TitleLobby _) { if(hud) hud.Clear(); }
        private void Spawn(PlayerAvatar player) { StartGame(); hud.Track(player); }
        protected override void OnModUnloaded()
        {
            HorayModAPI.OnStartGameClientside -= StartGame;
            HorayModAPI.OnStartSessionClientside -= StartSession;
            HorayModAPI.OnTitleMenuReady -= ReturnToTitle;
            HorayModAPI.OnPlayerAvatarSpawnedClientside -= Spawn;
            if(root) UnityEngine.Object.Destroy(root);
        }
    }

    internal sealed class Overlay : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(223,234,242,255);
        private static readonly Color Muted = new Color32(156,174,190,255);
        private static readonly Color Accent = new Color32(92,227,190,255);
        private static readonly Color Gold = new Color32(245,205,122,255);
        private readonly Dictionary<uint,PlayerAvatar> avatars = new Dictionary<uint,PlayerAvatar>();
        private readonly List<Meter.Reading> readings = new List<Meter.Reading>();
        private readonly Meter meter = new Meter();
        private readonly RunVisibility visibility = new RunVisibility();
        private string localFloor;
        private bool? lastShown;
        private readonly List<Line> rows = new List<Line>();
        private Font font;
        private RectTransform panel;
        private PixelText title, status;
        private bool hidden, fallbackInput, logged, rosterLogged, encounterLogged;
        private double next, nextRoster;
        private int scene;
        private sealed class Line
        {
            internal RectTransform Rect, Fill;
            internal PixelText Label, Value, Share;
        }

        internal void Track(PlayerAvatar p) { if (p) avatars[unchecked((uint)p.GetInstanceID())] = p; }
        internal void Clear()
        {
            visibility.Reset(); localFloor=null; lastShown=null;
            meter.Reset(); nextRoster=next=0; avatars.Clear(); encounterLogged=false;
            HidePanel();
        }
        private void HidePanel() { if(panel) panel.gameObject.SetActive(false); }

        private bool InPlayableRun()
        {
            var dm = DungeonManager.Instance;
            var localIdentity = NetworkClient.localPlayer;
            PlayerAvatar player = null;
            if (localIdentity)
            {
                var spawner = localIdentity.GetComponent<PlayerSpawner>();
                player = spawner ? spawner.PlayerAvatar : localIdentity.GetComponent<PlayerAvatar>();
            }
            if (!player) player = avatars.Values.FirstOrDefault(a => a && (a.isLocalPlayer || (a.spawner && a.spawner.isLocalPlayer)));

            var guid = player ? player.currentFloorGuid : null;
            if (!dm || string.IsNullOrEmpty(guid) || !dm.generatedFloors.TryGetValue(guid, out var data) || data == null)
                return visibility.Observe(false,false,false);

            var stage = dm.FindStage(data.stageName);
            var floor = FloorGenerator.FindByGuid(guid);
            var home = dm.FindHomeFloor();
            bool knownOutside = stage is StageEntity_GrasslandTown || stage is StageEntity_Lobby
                || (home != null && string.Equals(guid, home.guid, StringComparison.Ordinal))
                || (floor && floor.isTrainingFloor);
            bool ready = stage && floor && floor.IsFloorFinalized && !knownOutside;
            bool result = ready && (dm.isGiveUpRun ||
                UnityEngine.Object.FindObjectsByType<UI_GameOverLabel>(FindObjectsSortMode.None)
                    .Any(ui=>ui && ui.IsOpened));
            var show = visibility.Observe(ready, knownOutside, result);
            if (lastShown != show)
            {
                lastShown=show;
                Debug.Log("[SephiriaDps] Run HUD " + (show ? "visible on " + floor.FloorDataName : result ? "hidden: run result" : "hidden: outside or transitioning"));
            }
            if (!show)
            {
                if (knownOutside && localFloor != null) { localFloor=null; meter.Reset(); encounterLogged=false; }
                return false;
            }
            if (!string.Equals(localFloor,guid,StringComparison.Ordinal))
            {
                localFloor=guid; meter.Reset(); encounterLogged=false;
            }
            return true;
        }
        private void Update()
        {
            try
            {
                if (Keyboard.current != null ? Keyboard.current.f8Key.wasPressedThisFrame : LegacyToggle()) hidden = !hidden;
                if (panel && hidden) panel.gameObject.SetActive(false);
                var now = Time.unscaledTimeAsDouble;
                if (now < next) return;
                next = now + .5;
                var activeScene = SceneManager.GetActiveScene().handle;
                if (scene != activeScene) { Clear(); scene=activeScene; next=now+.5; }
                if (now >= nextRoster)
                {
                    nextRoster = now + 2;
                    foreach (var a in UnityEngine.Object.FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None)) Track(a);
                    foreach (var key in avatars.Where(kv=>!kv.Value).Select(kv=>kv.Key).ToArray()) avatars.Remove(key);
                }
                if (!InPlayableRun()) { HidePanel(); return; }
                readings.Clear();
                bool battle = false;
                foreach (var entry in avatars)
                {
                    var a=entry.Value;
                    if(!a || !a.gameObject.activeInHierarchy) continue;
                    battle |= a.IsInBattle;
                    double sum=0;
                    foreach(var kv in a.dealsStatistics)
                        if(kv.Value>0 && !float.IsInfinity(kv.Value)) sum += kv.Value;
                    readings.Add(new Meter.Reading(entry.Key, string.IsNullOrWhiteSpace(a.Name) ? "#"+entry.Key : a.Name, sum));
                }
                if(readings.Count==0) { if(panel) panel.gameObject.SetActive(false); return; }
                if(!rosterLogged) { rosterLogged=true; Debug.Log("[SephiriaDps] Roster ready: "+readings.Count); }
                meter.Update(now,battle,readings);
                if(!encounterLogged && meter.HasEncounter) { encounterLogged=true; Debug.Log("[SephiriaDps] Encounter detected: "+(battle?"battle flag":"damage delta")); }
                if(hidden) { if(panel) panel.gameObject.SetActive(false); return; }
                EnsureUi();
                Render();
            }
            catch(Exception e)
            {
                if(!logged) { logged=true; Debug.LogError("[SephiriaDps] HUD disabled: "+e); }
                if(panel) panel.gameObject.SetActive(false);
                enabled=false;
            }
        }
        private bool LegacyToggle()
        {
            if(fallbackInput) return false;
            try { return Input.GetKeyDown(KeyCode.F8); }
            catch(InvalidOperationException) { fallbackInput=true; return false; }
        }
        private void EnsureUi()
        {
            if(panel) return;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(!font) throw new InvalidOperationException("Built-in font unavailable");
            try
            {
                var nameFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","Arial"},14);
                if(nameFont) font=nameFont;
            }
            catch (Exception) { /* Built-in fallback remains usable. */ }
            var c=gameObject.AddComponent<Canvas>(); c.renderMode=RenderMode.ScreenSpaceOverlay; c.sortingOrder=300;
            var scale=gameObject.AddComponent<CanvasScaler>();
            scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(1920,1080); scale.matchWidthOrHeight=.65f;
            panel=Box(transform,"DPS Rank",new Color32(15,21,30,235));
            panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(1,1);
            panel.anchoredPosition=new Vector2(-24,-320);
            title=Label(panel,"DPS RANK",14,Accent,TextAnchor.MiddleLeft,13,6,126,23);

            status=Label(panel,"",12,Muted,TextAnchor.MiddleRight,135,6,125,23);
            Label(panel,"PLAYER",10,Muted,TextAnchor.MiddleLeft,13,29,112,16);
            Label(panel,"DPS / TOTAL",10,Muted,TextAnchor.MiddleRight,126,29,81,16);
            Label(panel,"SHARE",10,Muted,TextAnchor.MiddleRight,212,29,48,16);
            Debug.Log("[SephiriaDps] HUD created");
        }
        private void Render()
        {
            var rank=meter.Rank();
            var total=rank.Sum(r=>r.Total);
            var n=Math.Min(4,rank.Length);
            panel.sizeDelta=new Vector2(274,48+31*n+8);
            panel.gameObject.SetActive(n>0);
            status.text=meter.Active ? "5s  ·  LIVE" : meter.HasEncounter ? "5s  ·  FINAL" : "5s  ·  READY";
            while(rows.Count<n) rows.Add(MakeLine(rows.Count));
            for(int i=0;i<rows.Count;i++)
            {
                var line=rows[i];
                line.Rect.gameObject.SetActive(i<n);
                if(i>=n) continue;
                var row=rank[i]; var share=total>0?row.Total/total:0;
                line.Label.text=(i+1)+".  "+row.Name;
                line.Label.Ink(i==0?Gold:Ink);
                line.Value.text=DamageDisplay.Pair(meter.Score(row), row.Total);
                line.Share.text=(share*100).ToString("0",CultureInfo.InvariantCulture)+"%";
                line.Fill.sizeDelta=new Vector2(line.Rect.rect.width*Mathf.Clamp01((float)share),line.Rect.rect.height);
            }
        }
        private Line MakeLine(int i)
        {
            var r=Box(panel,"Row "+i,new Color32(29,39,51,235)); Place(r,10,47+31*i,254,27);
            var result=new Line {Rect=r, Label=Label(r,"",12,Ink,TextAnchor.MiddleLeft,4,0,96,27),
                Value=Label(r,"",12,Ink,TextAnchor.MiddleRight,104,0,94,27),
                Share=Label(r,"",11,Muted,TextAnchor.MiddleRight,203,0,47,27),
                Fill=Box(r,"Share background",new Color32(44,68,88,235))};
            result.Value.FixedCharacters=DamageDisplay.MaxPairLength; Place(result.Fill,0,0,0,27); result.Fill.SetAsFirstSibling(); return result;
        }
        private static RectTransform Box(Transform parent,string name,Color color)
        {
            var g=new GameObject(name,typeof(RectTransform),typeof(Image));
            var r=g.GetComponent<RectTransform>(); r.SetParent(parent,false);
            var graphic=g.GetComponent<Image>(); graphic.raycastTarget=false; graphic.color=color;
            return r;
        }
        private PixelText Label(Transform p,string value,int size,Color color,TextAnchor align,float x,float y,float w,float h)
        {
            var g=new GameObject("Pixel label",typeof(RectTransform),typeof(PixelText)); g.transform.SetParent(p,false);
            Place(g.GetComponent<RectTransform>(),x,y,w,h);
            var pixel=g.GetComponent<PixelText>();
            pixel.DesignSize=size; pixel.Alignment=align; pixel.raycastTarget=false; pixel.Ink(color);
            var fallback=new GameObject("Unicode fallback",typeof(RectTransform),typeof(Text));
            var rect=fallback.GetComponent<RectTransform>(); rect.SetParent(g.transform,false);
            rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=rect.offsetMax=Vector2.zero;
            var label=fallback.GetComponent<Text>(); label.font=font; label.fontSize=size;
            label.alignment=align; label.raycastTarget=false; label.supportRichText=false;
            label.resizeTextForBestFit=true; label.resizeTextMinSize=9; label.resizeTextMaxSize=size;
            fallback.SetActive(false); pixel.Fallback=label; pixel.text=value;
            return pixel;
        }
        private static void Place(RectTransform r,float x,float y,float w,float h)
        {
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
            r.anchoredPosition=new Vector2(x,-y); r.sizeDelta=new Vector2(w,h);
        }
    }
}