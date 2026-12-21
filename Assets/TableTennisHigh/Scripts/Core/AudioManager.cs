using System.Collections.Generic;
using UnityEngine;

namespace TableTennisHigh
{
    /// <summary>Sound effects only. In-match audio is strictly limited to bat, table, ball and net impacts —
    /// no music, ambience, wind, water, crowd, stingers or power-up sounds. Menus keep quiet UI clicks.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I;
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        public void Init()
        {
            I = this;
            for (int i = 0; i < 10; i++) pool.Add(MakeSource("SfxPool" + i));
        }

        AudioSource MakeSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = false; s.spatialBlend = 0f; s.volume = 0f;
            return s;
        }

        public AudioClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null) Debug.LogWarning("[Audio] missing clip " + name);
            clips[name] = c;
            return c;
        }

        // Harmless legacy no-ops: no background music, stingers or ambience exist any more.
        public void PlayMusic(string name, float fadeIn = 0.9f) { }
        public void StopMusic(float fadeOut = 0.6f) { }
        public void DuckMusic(float amount) { }
        public void Stinger(string name, float vol = 0.9f) { }
        public void StopStinger() { }
        public void PlayAmbience(string name) { }

        static bool IsMatchImpactSound(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.StartsWith("paddle_") || name.StartsWith("table_") || name == "net_hit" || name == "floor_bounce" || name == "smash";
        }

        AudioSource NextPool()
        {
            for (int i = 0; i < pool.Count; i++) if (!pool[i].isPlaying) return pool[i];
            return pool[0];
        }

        public void Sfx(string name, float vol = 1f, float pitch = 1f, float pitchRand = 0.04f, float spatial = 1f)
        {
            // While a match is running, only bat / table / ball / net impact sounds are allowed.
            if (GameApp.I != null && GameApp.I.state == GameApp.AppState.Playing && !IsMatchImpactSound(name)) return;
            var c = Clip(name);
            if (c == null) return;
            var s = NextPool();
            s.pitch = pitch + Random.Range(-pitchRand, pitchRand);
            s.volume = Mathf.Clamp01(vol * SaveData.D.sfxVol * 1.05f);
            s.PlayOneShot(c, 1f);
        }

        public void Ui(string kind, float vol = 1f)
        {
            // No UI clicks or hovers during play; menus keep their quiet taps.
            if (GameApp.I != null && GameApp.I.state == GameApp.AppState.Playing) return;
            Sfx("ui_" + kind, vol, 1f, 0.01f);
        }
    }
}
