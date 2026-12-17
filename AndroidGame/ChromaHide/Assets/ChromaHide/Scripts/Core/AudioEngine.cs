using System;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Music and most interface sounds are synthesised at load time. Footsteps and the rifle use
    /// small bundled CC0 recordings, with procedural clips retained as fallbacks.
    /// </summary>
    public class AudioEngine
    {
        private const int Rate = 44100;

        private AudioSource music;
        private AudioSource ambience;
        private AudioSource sfx;
        private AudioSource brush;
        private AudioSource heartbeat;
        private AudioSource seekerSteps;
        private AudioClip waltz;
        private AudioClip drone;
        private AudioClip roomTone;
        private AudioClip brushLoop;
        private AudioClip heartbeatClip;
        private AudioClip[] marbleSteps;
        private AudioClip[] woodSteps;
        private AudioClip[] rugSteps;
        private AudioClip click;
        private AudioClip drip;
        private AudioClip shot;
        private AudioClip[] shotNear;
        private AudioClip[] shotFar;
        private AudioClip dryfire;
        private AudioClip reload;
        private AudioSource[] shotVoices;
        private int shotVoiceIndex;
        private AudioClip sting;
        private AudioClip winClip;
        private AudioClip loseClip;
        private AudioClip breath;
        private AudioClip bolt;
        private AudioClip whoosh;
        private AudioClip alarm;
        private float volume = 0.8f;
        private float musicBase = 0.34f;
        private float musicDuck = 1f;
        private MusicFader musicFader;

        /// <summary>Unscaled-time fade-out driver living on the audio host.</summary>
        private class MusicFader : MonoBehaviour
        {
            public AudioSource Source;
            public float From;
            public float Left;
            public float Total;
            public bool Active;

            private void Update()
            {
                if (!Active || Source == null) return;
                Left -= Time.unscaledDeltaTime;
                if (Left <= 0f)
                {
                    Active = false;
                    Source.Stop();
                    Source.volume = From;
                }
                else
                {
                    Source.volume = Mathf.Lerp(0f, From, Left / Total);
                }
            }
        }

        public void Init(GameObject host)
        {
            music = host.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            music.volume = 0.34f;

            musicFader = host.AddComponent<MusicFader>();
            musicFader.Source = music;

            ambience = host.AddComponent<AudioSource>();
            ambience.loop = true;
            ambience.playOnAwake = false;
            ambience.volume = 0.18f;

            sfx = host.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.volume = 0.7f;

            brush = host.AddComponent<AudioSource>();
            brush.loop = true;
            brush.playOnAwake = false;
            brush.volume = 0f;

            heartbeat = host.AddComponent<AudioSource>();
            heartbeat.loop = true;
            heartbeat.playOnAwake = false;
            heartbeat.volume = 0f;

            seekerSteps = host.AddComponent<AudioSource>();
            seekerSteps.loop = false;
            seekerSteps.playOnAwake = false;
            seekerSteps.volume = 0.8f;

            waltz = BuildWaltz();
            drone = BuildDrone();
            roomTone = BuildRoomTone();
            brushLoop = BuildBrushLoop();
            heartbeatClip = BuildHeartbeat();
            marbleSteps = LoadFootsteps("footstep_concrete", "marble");
            woodSteps = LoadFootsteps("footstep_wood", "wood");
            rugSteps = LoadFootsteps("footstep_carpet", "rug");
            click = BuildClick();
            drip = BuildDrip();
            shotNear = LoadShotVariants("Audio/rifle_shot_0");
            shotFar = LoadShotVariants("Audio/rifle_shot_far_0");
            if (shotNear.Length == 0) shotNear = new[] { BuildShot() };
            if (shotFar.Length == 0) shotFar = shotNear;
            shot = shotNear[0];
            reload = Resources.Load<AudioClip>("Audio/rifle_reload");
            if (reload == null) reload = BuildReload();
            dryfire = Resources.Load<AudioClip>("Audio/rifle_dryfire");

            shotVoices = new AudioSource[3];
            for (int i = 0; i < shotVoices.Length; i++)
            {
                GameObject voice = new GameObject("shotVoice" + i);
                voice.transform.SetParent(host.transform, false);
                AudioSource source = voice.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 7f;
                source.maxDistance = 90f;
                source.dopplerLevel = 0f;
                shotVoices[i] = source;
            }
            sting = BuildSting();
            winClip = BuildWin();
            loseClip = BuildLose();
            breath = BuildBreath();
            bolt = BuildBolt();
            whoosh = BuildWhoosh();
            alarm = BuildAlarm();

            ambience.clip = roomTone;
            ambience.Play();
            heartbeat.clip = heartbeatClip;
            heartbeat.Play();
            brush.clip = brushLoop;
        }

        private static AudioClip[] LoadFootsteps(string prefix, string fallbackSurface)
        {
            AudioClip[] loaded = new AudioClip[5];
            int count = 0;
            for (int i = 0; i < loaded.Length; i++)
            {
                loaded[i] = Resources.Load<AudioClip>("Audio/" + prefix + "_00" + i);
                if (loaded[i] != null) count++;
            }
            return count == loaded.Length ? loaded : BuildFootsteps(fallbackSurface);
        }

        /// <summary>Loads every clip matching "prefix" + index (rifle_shot_00, _01, ...) until one is missing.</summary>
        private static AudioClip[] LoadShotVariants(string prefix)
        {
            System.Collections.Generic.List<AudioClip> loaded = new System.Collections.Generic.List<AudioClip>();
            for (int i = 0; i < 8; i++)
            {
                AudioClip clip = Resources.Load<AudioClip>(prefix + i);
                if (clip == null) break;
                loaded.Add(clip);
            }
            return loaded.ToArray();
        }

        public void SetVolume(float v)
        {
            volume = Mathf.Clamp01(v);
            music.volume = musicBase * volume * musicDuck;
            ambience.volume = 0.18f * volume;
            sfx.volume = 0.72f * volume;
        }

        public void PlayPrepMusic()
        {
            if (musicFader != null) musicFader.Active = false;
            musicBase = 0.34f;
            music.clip = waltz;
            music.loop = true;
            music.volume = musicBase * volume * musicDuck;
            music.Play();
        }

        public void PlayHuntMusic()
        {
            if (musicFader != null) musicFader.Active = false;
            musicBase = 0.42f;
            music.clip = drone;
            music.loop = true;
            music.volume = musicBase * volume * musicDuck;
            music.Play();
        }

        public void StopMusic()
        {
            if (musicFader != null) musicFader.Active = false;
            musicDuck = 1f;
            music.Stop();
        }

        /// <summary>Rounds play without music: fade whatever is currently looping over a couple of seconds.</summary>
        public void FadeOutMusic(float duration = 2.2f)
        {
            if (!music.isPlaying || musicFader == null) return;
            musicFader.From = music.volume;
            musicFader.Total = Mathf.Max(0.01f, duration);
            musicFader.Left = musicFader.Total;
            musicFader.Active = true;
        }

        public void DuckMusic(float amount)
        {
            musicDuck = Mathf.Clamp01(amount);
            music.volume = musicBase * volume * musicDuck;
        }

        public void UI()
        {
            sfx.PlayOneShot(click, 0.55f * volume);
        }

        public void Hover()
        {
            sfx.PlayOneShot(click, 0.25f * volume);
        }

        public void Footstep(string surface, float loudness = 1f)
        {
            AudioClip[] set = surface == "marble" ? marbleSteps : surface == "rug" ? rugSteps : woodSteps;
            AudioClip clip = set[UnityEngine.Random.Range(0, set.Length)];
            sfx.PlayOneShot(clip, 0.25f * loudness * volume * UnityEngine.Random.Range(0.88f, 1.06f));
        }

        public void SeekerFootstep(float distance, string surface = "marble", float pan = 0f)
        {
            AudioClip[] set = surface == "rug" ? rugSteps : surface == "wood" ? woodSteps : marbleSteps;
            AudioClip clip = set[UnityEngine.Random.Range(0, set.Length)];
            float vol = Mathf.Clamp01(1f - distance / 22f) * 0.375f * volume;
            if (vol <= 0.01f) return;
            seekerSteps.panStereo = Mathf.Clamp(pan, -1f, 1f) * 0.8f;
            seekerSteps.PlayOneShot(clip, vol);
        }

        public void BreathAt(Vector3 position, float loudness)
        {
            AudioSource.PlayClipAtPoint(breath, position, Mathf.Clamp01(loudness) * 0.6f * volume);
        }

        public void HiderStep(Vector3 position, float loudness, string surface = "wood")
        {
            AudioClip[] set = surface == "rug" ? rugSteps : surface == "wood" ? woodSteps : marbleSteps;
            AudioSource.PlayClipAtPoint(set[UnityEngine.Random.Range(0, set.Length)], position, loudness * 0.175f * volume);
        }

        public void BrushStart()
        {
            brush.volume = 0.22f * volume;
            if (!brush.isPlaying) brush.Play();
        }

        public void BrushStop()
        {
            brush.volume = 0f;
            if (brush.isPlaying) brush.Stop();
        }

        public void Drip()
        {
            sfx.PlayOneShot(drip, 0.3f * volume);
        }

        public void DripBig()
        {
            sfx.PlayOneShot(drip, 0.5f * volume);
        }

        public void Shot()
        {
            sfx.PlayOneShot(PickShot(shotNear), 0.95f * volume);
        }

        /// <summary>A gunshot heard at a world position: other players, or the Curator firing across the room.</summary>
        public void ShotAt(Vector3 position)
        {
            if (shotVoices == null || shotVoices.Length == 0)
            {
                Shot();
                return;
            }
            AudioSource voice = shotVoices[shotVoiceIndex];
            shotVoiceIndex = (shotVoiceIndex + 1) % shotVoices.Length;
            voice.transform.position = position;
            voice.PlayOneShot(PickShot(shotFar), 0.95f * volume);
        }

        private int lastNear = -1;
        private int lastFar = -1;

        private AudioClip PickShot(AudioClip[] variants)
        {
            if (variants.Length == 1) return variants[0];
            bool near = variants == shotNear;
            int last = near ? lastNear : lastFar;
            int index = UnityEngine.Random.Range(0, variants.Length - 1);
            if (index >= last) index++;
            if (near) lastNear = index;
            else lastFar = index;
            return variants[index];
        }

        public void Reload()
        {
            sfx.PlayOneShot(reload, 0.85f * volume);
        }

        public void Empty()
        {
            sfx.PlayOneShot(dryfire != null ? dryfire : click, 0.8f * volume);
        }

        public void Alert()
        {
            sfx.PlayOneShot(sting, 0.7f * volume);
        }

        public void Alarm()
        {
            sfx.PlayOneShot(alarm, 0.55f * volume);
        }

        public void Bolt()
        {
            sfx.PlayOneShot(bolt, 0.5f * volume);
        }

        public void Whoosh()
        {
            sfx.PlayOneShot(whoosh, 0.4f * volume);
        }

        public void Win()
        {
            sfx.PlayOneShot(winClip, 0.8f * volume);
        }

        public void Lose()
        {
            sfx.PlayOneShot(loseClip, 0.8f * volume);
        }

        public void SetHeartbeat(float danger)
        {
            float target = Mathf.Clamp01(danger) * 0.55f * volume;
            heartbeat.volume = target;
            heartbeat.pitch = 0.85f + Mathf.Clamp01(danger) * 0.5f;
        }

        /// <summary>Writes the generated clips to disk for offline listening and analysis.</summary>
        public void ExportSamples(string folder)
        {
            System.IO.Directory.CreateDirectory(folder);
            for (int i = 0; i < marbleSteps.Length; i++)
            {
                WriteWav(System.IO.Path.Combine(folder, "step_marble_" + i + ".wav"), marbleSteps[i]);
                WriteWav(System.IO.Path.Combine(folder, "step_wood_" + i + ".wav"), woodSteps[i]);
                WriteWav(System.IO.Path.Combine(folder, "step_rug_" + i + ".wav"), rugSteps[i]);
            }
            WriteWav(System.IO.Path.Combine(folder, "rifle.wav"), shot);
            WriteWav(System.IO.Path.Combine(folder, "brush.wav"), brushLoop);
            WriteWav(System.IO.Path.Combine(folder, "heartbeat.wav"), heartbeatClip);
            WriteWav(System.IO.Path.Combine(folder, "room_tone.wav"), roomTone);
            Debug.Log("[ChromaHide] audio samples exported to " + folder);
        }

        private static void WriteWav(string path, AudioClip clip)
        {
            float[] data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            using (System.IO.BinaryWriter writer = new System.IO.BinaryWriter(System.IO.File.Create(path)))
            {
                int bytes = data.Length * 2;
                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + bytes);
                writer.Write(new[] { 'W', 'A', 'V', 'E' });
                writer.Write(new[] { 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)clip.channels);
                writer.Write(clip.frequency);
                writer.Write(clip.frequency * clip.channels * 2);
                writer.Write((short)(clip.channels * 2));
                writer.Write((short)16);
                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(bytes);
                for (int i = 0; i < data.Length; i++)
                    writer.Write((short)Mathf.Clamp(Mathf.RoundToInt(data[i] * 32767f), -32768, 32767));
            }
        }

        /* ---------------------------------------------------------------- */
        /* Synthesis                                                         */
        /* ---------------------------------------------------------------- */

        private static AudioClip Make(string name, float seconds, int channels, Action<float[], int> fill)
        {
            int length = Mathf.CeilToInt(seconds * Rate);
            float[] data = new float[length * channels];
            fill(data, channels);
            AudioClip clip = AudioClip.Create(name, length, channels, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void AddTone(float[] data, int channels, float start, float duration, float frequency, float amplitude,
            float pan, int harmonics, float decay, float detune = 0f)
        {
            int startSample = Mathf.RoundToInt(start * Rate);
            int count = Mathf.RoundToInt(duration * Rate);
            float leftGain = Mathf.Sqrt(0.5f * (1f - pan));
            float rightGain = Mathf.Sqrt(0.5f * (1f + pan));
            for (int i = 0; i < count; i++)
            {
                int index = startSample + i;
                if (index < 0 || index >= data.Length / channels) continue;
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * decay);
                float attack = Mathf.Clamp01(t / 0.012f);
                float value = 0f;
                for (int h = 1; h <= harmonics; h++)
                {
                    float f = frequency * h * (1f + detune * h);
                    value += Mathf.Sin(MathX.Tau * f * t) / (h * h * 0.7f + 0.3f);
                }
                value *= env * attack * amplitude;
                data[index * channels] += value * leftGain;
                if (channels > 1) data[index * channels + 1] += value * rightGain;
            }
        }

        private static void AddNoise(float[] data, int channels, float start, float duration, float amplitude, float pan,
            float lowPass, float decay)
        {
            int startSample = Mathf.RoundToInt(start * Rate);
            int count = Mathf.RoundToInt(duration * Rate);
            float leftGain = Mathf.Sqrt(0.5f * (1f - pan));
            float rightGain = Mathf.Sqrt(0.5f * (1f + pan));
            float filtered = 0f;
            for (int i = 0; i < count; i++)
            {
                int index = startSample + i;
                if (index < 0 || index >= data.Length / channels) continue;
                float t = i / (float)Rate;
                float white = UnityEngine.Random.Range(-1f, 1f);
                filtered += (white - filtered) * Mathf.Clamp01(lowPass);
                float env = Mathf.Exp(-t * decay);
                float value = filtered * env * amplitude;
                data[index * channels] += value * leftGain;
                if (channels > 1) data[index * channels + 1] += value * rightGain;
            }
        }

        private static void AddThump(float[] data, int channels, float start, float amplitude, float frequency, float decay)
        {
            int startSample = Mathf.RoundToInt(start * Rate);
            int count = Mathf.RoundToInt(0.5f * Rate);
            for (int i = 0; i < count; i++)
            {
                int index = startSample + i;
                if (index < 0 || index >= data.Length / channels) continue;
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * decay);
                float value = Mathf.Sin(MathX.Tau * frequency * t) * env * amplitude;
                data[index * channels] += value;
                if (channels > 1) data[index * channels + 1] += value;
            }
        }

        private static void Reverb(float[] data, int channels, float delaySeconds, float gain)
        {
            int delay = Mathf.RoundToInt(delaySeconds * Rate);
            for (int i = delay; i < data.Length / channels; i++)
            {
                int src = (i - delay) * channels;
                int dst = i * channels;
                for (int c = 0; c < channels; c++)
                    data[dst + c] += data[src + c] * gain;
            }
        }

        private static AudioClip BuildWaltz()
        {
            float bar = 2.1f;
            int bars = 9;
            float length = bar * bars;
            return Make("waltz", length, 2, (data, channels) =>
            {
                float[][] chords =
                {
                    new[] { 110f, 130.81f, 164.81f },
                    new[] { 87.31f, 110f, 130.81f },
                    new[] { 130.81f, 164.81f, 196f },
                    new[] { 82.41f, 103.83f, 123.47f }
                };
                for (int b = 0; b < bars; b++)
                {
                    float[] chord = chords[b % chords.Length];
                    float start = b * bar;
                    AddTone(data, channels, start, 1.5f, chord[0] * 0.5f, 0.20f, -0.15f, 2, 1.6f);
                    AddTone(data, channels, start + 0.02f, 1.2f, chord[0], 0.10f, -0.2f, 3, 2.0f);
                    AddTone(data, channels, start + bar / 3f, 1.0f, chord[1], 0.10f, 0.1f, 3, 2.4f);
                    AddTone(data, channels, start + bar * 2f / 3f, 1.0f, chord[2], 0.09f, 0.25f, 3, 2.6f);
                    // melody
                    float[] melody = { 440f, 523.25f, 493.88f, 392f, 440f, 523.25f, 659.25f, 587.33f, 440f };
                    float note = melody[b % melody.Length];
                    AddTone(data, channels, start + 0.04f, 1.6f, note, 0.055f, 0.05f, 4, 2.2f, 0.001f);
                    if (b % 3 == 2) AddTone(data, channels, start + bar * 2f / 3f + 0.05f, 1.2f, note * 1.5f, 0.035f, 0.3f, 3, 2.8f);
                }
                Reverb(data, channels, 0.11f, 0.28f);
                Reverb(data, channels, 0.23f, 0.16f);
                Reverb(data, channels, 0.37f, 0.09f);
                Normalize(data, 0.62f);
                // fade the loop edges
                FadeEdges(data, channels, 0.05f);
            });
        }

        private static AudioClip BuildDrone()
        {
            return Make("hunt drone", 12f, 2, (data, channels) =>
            {
                for (int i = 0; i < data.Length / channels; i++)
                {
                    float t = i / (float)Rate;
                    float pulse = 0.65f + Mathf.Sin(MathX.Tau * 0.09f * t) * 0.15f;
                    float value = Mathf.Sin(MathX.Tau * 55f * t) * 0.10f
                                  + Mathf.Sin(MathX.Tau * 82.41f * t) * 0.05f
                                  + Mathf.Sin(MathX.Tau * 110f * t + Mathf.Sin(t * 0.3f)) * 0.03f;
                    data[i * channels] += value * pulse;
                    if (channels > 1) data[i * channels + 1] += value * pulse;
                }
                AddNoise(data, channels, 0f, 12f, 0.02f, 0f, 0.02f, 0f);
                Reverb(data, channels, 0.25f, 0.2f);
                Normalize(data, 0.5f);
                FadeEdges(data, channels, 0.6f);
            });
        }

        private static AudioClip BuildRoomTone()
        {
            return Make("room tone", 10f, 2, (data, channels) =>
            {
                float low = 0f;
                for (int i = 0; i < data.Length / channels; i++)
                {
                    float white = UnityEngine.Random.Range(-1f, 1f);
                    low += (white - low) * 0.002f;
                    float t = i / (float)Rate;
                    float value = low * 0.9f + Mathf.Sin(MathX.Tau * 41f * t) * 0.012f + Mathf.Sin(MathX.Tau * 63f * t) * 0.006f;
                    data[i * channels] = value;
                    if (channels > 1) data[i * channels + 1] = value * 0.95f;
                }
                Normalize(data, 0.35f);
                FadeEdges(data, channels, 0.5f);
            });
        }

        private static AudioClip BuildBrushLoop()
        {
            return Make("brush", 1.6f, 1, (data, channels) =>
            {
                float low = 0f;
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float white = UnityEngine.Random.Range(-1f, 1f);
                    low += (white - low) * 0.08f;
                    float amp = 0.45f + Mathf.Sin(MathX.Tau * 3.2f * t) * 0.2f;
                    data[i] = low * amp * 0.5f;
                }
                FadeEdges(data, channels, 0.08f);
            });
        }

        private static AudioClip BuildHeartbeat()
        {
            return Make("heartbeat", 1.05f, 1, (data, channels) =>
            {
                AddThump(data, channels, 0f, 0.9f, 55f, 12f);
                AddThump(data, channels, 0.26f, 0.6f, 48f, 14f);
                Normalize(data, 0.8f);
            });
        }

        private static AudioClip[] BuildFootsteps(string surface)
        {
            AudioClip[] clips = new AudioClip[4];
            for (int v = 0; v < clips.Length; v++)
            {
                int variant = v;
                clips[v] = Make("step " + surface + v, 0.38f, 1, (data, channels) => BuildFootstep(data, channels, surface, variant));
            }
            return clips;
        }

        /// <summary>
        /// A footstep is four short layers, not one noise burst: the heel transient, the body
        /// thud with a falling pitch, a surface tail (marble ring, hollow wood knock, wool
        /// muffling) and a small toe scuff. Random pitch and timing per variant stop the
        /// repetition reading as a machine gun of identical clicks.
        /// </summary>
        private static void BuildFootstep(float[] data, int channels, string surface, int variant)
        {
            Rng rng = new Rng((uint)(7919 + variant * 131 + surface.Length * 617));
            bool rug = surface == "rug";
            bool marble = surface == "marble";
            float pitch = 1f + rng.Range(-0.07f, 0.07f);
            float heel = rng.Range(0f, 0.006f);

            float heelAmp = rug ? 0.1f : marble ? 0.95f : 0.62f;
            float heelFreq = (marble ? 2500f : surface == "wood" ? 1350f : 600f) * pitch;
            AddBandNoise(data, channels, heel, 0.1f, heelAmp, heelFreq, marble ? 1.5f : 1.1f, marble ? 55f : 45f, 0f, rng);

            float thudFreq = (marble ? 106f : surface == "wood" ? 90f : 64f) * pitch;
            AddThudSweep(data, channels, heel + 0.001f, rug ? 0.13f : 0.17f, rug ? 0.18f : 0.5f,
                thudFreq, thudFreq * 0.52f, rug ? 34f : 29f);

            if (marble)
            {
                AddTone(data, channels, heel, 0.07f, 1680f * pitch, 0.045f, 0f, 2, 58f);
                AddTone(data, channels, heel, 0.045f, 2650f * pitch, 0.024f, 0f, 1, 78f);
                AddBandNoise(data, channels, heel + 0.004f, 0.1f, 0.06f, 720f * pitch, 1.4f, 36f, 0f, rng);
            }
            else if (surface == "wood")
            {
                AddTone(data, channels, heel + 0.002f, 0.1f, 248f * pitch, 0.05f, 0f, 3, 32f);
                AddBandNoise(data, channels, heel + 0.004f, 0.12f, 0.12f, 430f * pitch, 2.4f, 34f, 0f, rng);
            }
            else
            {
                AddBandNoise(data, channels, heel + 0.006f, 0.1f, 0.04f, 220f * pitch, 0.8f, 40f, 0f, rng);
            }

            float toe = heel + rng.Range(0.055f, 0.088f);
            AddBandNoise(data, channels, toe, 0.07f, rug ? 0.028f : 0.09f, marble ? 900f : 560f, 1f, 55f, 0f, rng);
            if (!rug) AddThudSweep(data, channels, toe, 0.07f, 0.07f, thudFreq * 0.9f, thudFreq * 0.7f, 42f);

            if (!rug)
            {
                Reverb(data, channels, 0.1f, 0.14f);
                Reverb(data, channels, 0.21f, 0.06f);
            }
            Normalize(data, rug ? 0.6f : 0.8f);
            FadeEdges(data, channels, 0.004f);
        }

        private static void AddBandNoise(float[] data, int channels, float start, float duration, float amplitude,
            float frequency, float q, float decay, float pan, Rng rng)
        {
            int startSample = Mathf.RoundToInt(start * Rate);
            int count = Mathf.RoundToInt(duration * Rate);
            float leftGain = Mathf.Sqrt(0.5f * (1f - pan));
            float rightGain = Mathf.Sqrt(0.5f * (1f + pan));
            float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(frequency, Rate * 0.16f) / Rate);
            float damp = 1f / Mathf.Max(0.5f, q);
            float low = 0f;
            float band = 0f;
            for (int i = 0; i < count; i++)
            {
                int index = startSample + i;
                if (index < 0 || index >= data.Length / channels) continue;
                float t = i / (float)Rate;
                float white = rng.Range(-1f, 1f);
                low += f * band;
                float high = white - low - damp * band;
                band += f * high;
                float env = Mathf.Exp(-t * decay);
                float attack = Mathf.Clamp01(t / 0.0025f);
                float value = band * env * attack * amplitude;
                data[index * channels] += value * leftGain;
                if (channels > 1) data[index * channels + 1] += value * rightGain;
            }
        }

        private static void AddThudSweep(float[] data, int channels, float start, float duration, float amplitude,
            float from, float to, float decay)
        {
            int startSample = Mathf.RoundToInt(start * Rate);
            int count = Mathf.RoundToInt(duration * Rate);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                int index = startSample + i;
                if (index < 0 || index >= data.Length / channels) continue;
                float t = i / (float)Rate;
                float k = Mathf.Clamp01(t / Mathf.Max(0.001f, duration));
                float frequency = Mathf.Lerp(from, to, k * k);
                phase += MathX.Tau * frequency / Rate;
                float env = Mathf.Exp(-t * decay);
                float attack = Mathf.Clamp01(t / 0.003f);
                float value = (Mathf.Sin(phase) + Mathf.Sin(phase * 2f) * 0.18f) * env * attack * amplitude;
                data[index * channels] += value;
                if (channels > 1) data[index * channels + 1] += value;
            }
        }

        private static AudioClip BuildClick()
        {
            return Make("click", 0.1f, 1, (data, channels) =>
            {
                AddTone(data, channels, 0f, 0.07f, 1200f, 0.5f, 0f, 2, 60f);
                AddNoise(data, channels, 0f, 0.04f, 0.25f, 0f, 0.6f, 90f);
                Normalize(data, 0.6f);
            });
        }

        private static AudioClip BuildDrip()
        {
            return Make("drip", 0.22f, 1, (data, channels) =>
            {
                AddTone(data, channels, 0f, 0.2f, 900f, 0.35f, 0f, 2, 18f);
                AddTone(data, channels, 0.02f, 0.18f, 1350f, 0.2f, 0f, 1, 24f);
                Normalize(data, 0.5f);
            });
        }

        private static AudioClip BuildShot()
        {
            return Make("rifle", 1.2f, 2, (data, channels) =>
            {
                AddNoise(data, channels, 0f, 0.35f, 0.95f, 0f, 0.85f, 12f);
                AddThump(data, channels, 0f, 0.9f, 62f, 8f);
                AddNoise(data, channels, 0.05f, 1.1f, 0.12f, 0f, 0.06f, 3f);
                Reverb(data, channels, 0.17f, 0.25f);
                Reverb(data, channels, 0.31f, 0.12f);
                Normalize(data, 0.9f);
            });
        }

        private static AudioClip BuildReload()
        {
            return Make("reload", 0.5f, 1, (data, channels) =>
            {
                AddNoise(data, channels, 0f, 0.08f, 0.5f, 0f, 0.5f, 60f);
                AddNoise(data, channels, 0.18f, 0.08f, 0.45f, 0f, 0.4f, 50f);
                AddTone(data, channels, 0.32f, 0.12f, 700f, 0.2f, 0f, 2, 40f);
                Normalize(data, 0.6f);
            });
        }

        private static AudioClip BuildSting()
        {
            return Make("detection", 2.4f, 2, (data, channels) =>
            {
                AddTone(data, channels, 0f, 2.3f, 220f, 0.18f, -0.3f, 4, 0.7f);
                AddTone(data, channels, 0.04f, 2.2f, 233.08f, 0.16f, 0.3f, 4, 0.7f);
                AddTone(data, channels, 0.08f, 2.1f, 311.13f, 0.1f, 0f, 3, 0.8f);
                AddNoise(data, channels, 0f, 1.6f, 0.05f, 0f, 0.1f, 1.2f);
                Normalize(data, 0.7f);
            });
        }

        private static AudioClip BuildWin()
        {
            return Make("win", 2.8f, 2, (data, channels) =>
            {
                float[] notes = { 261.63f, 329.63f, 392f, 523.25f, 659.25f };
                for (int i = 0; i < notes.Length; i++)
                    AddTone(data, channels, i * 0.16f, 2.2f, notes[i], 0.14f, (i - 2) * 0.15f, 3, 1.2f);
                AddTone(data, channels, 0f, 2.5f, 130.81f, 0.08f, 0f, 2, 1f);
                Reverb(data, channels, 0.2f, 0.3f);
                Normalize(data, 0.7f);
            });
        }

        private static AudioClip BuildLose()
        {
            return Make("lose", 3.2f, 2, (data, channels) =>
            {
                float[] notes = { 110f, 116.54f, 164.81f, 174.61f };
                for (int i = 0; i < notes.Length; i++)
                    AddTone(data, channels, i * 0.1f, 2.9f, notes[i], 0.14f, (i - 1.5f) * 0.2f, 4, 0.55f);
                AddNoise(data, channels, 0f, 2.5f, 0.04f, 0f, 0.03f, 0.6f);
                Reverb(data, channels, 0.25f, 0.25f);
                Normalize(data, 0.75f);
            });
        }

        private static AudioClip BuildBreath()
        {
            return Make("breath", 0.9f, 1, (data, channels) =>
            {
                float low = 0f;
                int n = data.Length;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float white = UnityEngine.Random.Range(-1f, 1f);
                    low += (white - low) * 0.12f;
                    float env = Mathf.Sin(Mathf.Clamp01(t / 0.9f) * Mathf.PI);
                    data[i] = low * env * 0.35f;
                }
                Normalize(data, 0.6f);
            });
        }

        private static AudioClip BuildBolt()
        {
            return Make("bolt", 0.6f, 1, (data, channels) =>
            {
                AddNoise(data, channels, 0f, 0.4f, 0.4f, 0f, 0.35f, 9f);
                AddTone(data, channels, 0f, 0.25f, 320f, 0.1f, 0f, 2, 18f);
                Normalize(data, 0.6f);
            });
        }

        private static AudioClip BuildWhoosh()
        {
            return Make("whoosh", 0.8f, 1, (data, channels) =>
            {
                float low = 0f;
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float white = UnityEngine.Random.Range(-1f, 1f);
                    low += (white - low) * (0.02f + t * 0.3f);
                    float env = Mathf.Sin(Mathf.Clamp01(t / 0.8f) * Mathf.PI);
                    data[i] = low * env * 0.4f;
                }
                Normalize(data, 0.5f);
            });
        }

        private static AudioClip BuildAlarm()
        {
            return Make("alarm", 1.2f, 1, (data, channels) =>
            {
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float gate = Mathf.Sin(MathX.Tau * 2.2f * t) > 0f ? 1f : 0.25f;
                    data[i] = Mathf.Sin(MathX.Tau * 440f * t) * 0.12f * gate * Mathf.Exp(-t * 0.8f);
                }
                Normalize(data, 0.5f);
            });
        }

        private static void Normalize(float[] data, float peak)
        {
            float max = 0f;
            for (int i = 0; i < data.Length; i++) max = Mathf.Max(max, Mathf.Abs(data[i]));
            if (max < 0.0001f) return;
            float scale = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= scale;
        }

        private static void FadeEdges(float[] data, int channels, float seconds)
        {
            int frames = data.Length / channels;
            int fade = Mathf.Min(frames / 2, Mathf.RoundToInt(seconds * Rate));
            for (int i = 0; i < fade; i++)
            {
                float a = i / (float)fade;
                for (int c = 0; c < channels; c++)
                {
                    data[i * channels + c] *= a;
                    data[(frames - 1 - i) * channels + c] *= a;
                }
            }
        }
    }
}
