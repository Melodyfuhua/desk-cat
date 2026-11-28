using System;
using System.IO;
using System.Media;
using System.Reflection;

namespace DeskCat {
    // All cues are embedded and preloaded, so playback has no file/network dependency.
    public sealed class SwitchAudio : IDisposable {
        readonly SoundPlayer[] players = new SoundPlayer[3];
        readonly Stream[] streams = new Stream[3];
        readonly double[] times = { 1.95, 3.0, 3.35 };
        int next;
        bool enabled;
        bool ready = true;
        public SwitchAudio(bool enabled) {
            this.enabled = enabled;
            string[] names = { "confront", "hiss", "scared" };
            try {
                for(int i=0;i<players.Length;i++) {
                    streams[i] = Assembly.GetExecutingAssembly().GetManifestResourceStream("DeskCat.Sound." + names[i]);
                    if(streams[i] == null) throw new InvalidDataException("Missing sound: " + names[i]);
                    players[i] = new SoundPlayer(streams[i]);
                    players[i].Load();
                }
            } catch(Exception ex) {
                if(!(ex is IOException) && !(ex is InvalidOperationException) && !(ex is System.TimeoutException)) throw;
                // An audio-device or asset failure must not interrupt the desktop pet.
                ready = false;
            }
        }
        public bool Enabled {
            get { return enabled; }
            set { enabled = value; if(!enabled) Stop(); }
        }
        public void Update(double elapsed) {
            // Advance muted/skipped cues too: unmuting never replays stale sounds.
            int cue = -1;
            while(next<times.Length && elapsed>=times[next]) cue=next++;
            if(cue<0 || !enabled || !ready || elapsed-times[cue]>.2) return;
            try { players[cue].Play(); }
            catch(InvalidOperationException) { ready=false; }
        }
        public void Stop() {
            foreach(var player in players) if(player!=null) player.Stop();
        }
        public void Dispose() {
            Stop();
            foreach(var player in players) if(player!=null) player.Dispose();
            foreach(var stream in streams) if(stream!=null) stream.Dispose();
        }
        public static void VerifyAssets() {
            using(var audio = new SwitchAudio(false)) {
                if(!audio.ready) throw new InvalidDataException("Unable to load embedded sounds");
                audio.Update(0); audio.Update(1.95); audio.Update(3.0); audio.Update(3.35);
                if(audio.next!=3) throw new InvalidOperationException("Sound cue sequence failed");
                audio.Enabled=true; audio.Update(6.25);
                audio.Enabled=false;
            }
        }
    }
}
