using UnityEngine;

namespace TrashEmpire
{
    internal enum MusicZone { City, Market, Park, Playground, Carousel, Industry }
    internal enum Sound { Click, Sale, Upgrade, Restored, Bottle, Glass, Cardboard, Product, Crusher, PressFeed, PressReady, Install, Damage, Repair, OrderComplete, WindowOpen, WindowClose, Toggle }

    internal interface IGameAudio
    {
        void SetMusic(MusicZone zone);
        void Play(Sound sound);
    }

    internal sealed class GameAudio : IGameAudio, System.IDisposable
    {
        readonly ShiftModel model;
        readonly AudioPlan plan;
        readonly AudioSource music, effects;
        AudioClip tune;

        AudioClip CarouselTune()
        {
            if (plan.carousel) return plan.carousel;
            if (tune) return tune;
            const int rate = 16000, step = 5000;
            int[] notes = {72,76,79,84,81,79,76,72,74,77,81,84,83,79,77,74};
            var samples = new float[step*notes.Length];
            for (int n=0;n<notes.Length;n++)
            {
                float hz = 440*Mathf.Pow(2,(notes[n]-69)/12f);
                for (int i=0;i<step;i++)
                {
                    float t = (float)i/rate;
                    float phase = 2*Mathf.PI*hz*t;
                    samples[n*step+i] = .2f*Mathf.Sin(Mathf.PI*i/step)*Mathf.Exp(-6*t)*
                        (Mathf.Sin(phase)+.26f*Mathf.Sin(phase*2)+.4f*Mathf.Sin(phase*.5f));
                }
            }
            tune = AudioClip.Create("Carousel",samples.Length,1,rate,false);
            tune.SetData(samples,0);
            return tune;
        }
        readonly AudioListener ownedListener;
        readonly float[] next = new float[System.Enum.GetValues(typeof(Sound)).Length];

        [VContainer.Inject]
        public GameAudio(Camera camera, AudioPlan plan, ShiftModel model)
        {
            this.plan = plan;
            if (!Object.FindFirstObjectByType<AudioListener>())
                ownedListener = camera.gameObject.AddComponent<AudioListener>();
            AudioSource Channel(string label)
            {
                var go = new GameObject(label);
                go.transform.SetParent(camera.transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                return source;
            }
            music = Channel("Music");
            music.loop = true;
            effects = Channel("Effects");
            this.model = model;
            model.VolumeChanged += ApplyVolume;
            ApplyVolume();
        }

        void ApplyVolume()
        {
            music.volume = plan.musicVolume * model.MusicGain;
            effects.volume = model.EffectsGain;
        }

        public void SetMusic(MusicZone zone)
        {
            var track = zone switch
            {
                MusicZone.Carousel => CarouselTune(),
                MusicZone.Industry => plan.industry,
                MusicZone.Market => plan.market,
                MusicZone.Park => plan.park,
                MusicZone.Playground => plan.playground,
                _ => plan.city
            };
            if (!track) track = plan.city;
            if (music.clip == track) return;
            // Keep the current zone audible while the next clip finishes preloading.
            if (track && track.loadState == AudioDataLoadState.Loading) return;
            if (track && track.loadState == AudioDataLoadState.Failed) return;
            music.Stop();
            music.clip = track;
            if (track) music.Play();
        }

        int crusherIndex;

        public void Play(Sound sound)
        {
            var clip = sound switch
            {
                Sound.Damage => plan.damage,
                Sound.Repair => plan.repair,
                Sound.OrderComplete => plan.orderComplete,
                Sound.Click => plan.click,
                Sound.Toggle => plan.toggle ? plan.toggle : plan.click,
                Sound.WindowOpen => plan.windowOpen,
                Sound.WindowClose => plan.windowClose,
                Sound.Sale => plan.sale,
                Sound.Upgrade => plan.upgrade,
                Sound.Restored => plan.restored,
                Sound.Bottle => plan.bottle,
                Sound.Glass => plan.glass,
                Sound.Cardboard => plan.cardboard,
                Sound.Product => plan.product,
                Sound.Crusher when plan.crusherHits is { Length: > 0 } => plan.crusherHits[crusherIndex],
                Sound.PressFeed => plan.pressFeed,
                Sound.PressReady => plan.pressReady,
                Sound.Install => plan.install,
                _ => null
            };
            if (!clip || Time.unscaledTime < next[(int)sound]) return;
            if (sound == Sound.Crusher) crusherIndex = (crusherIndex + 1) % plan.crusherHits.Length;
            next[(int)sound] = Time.unscaledTime + plan.repeatDelay;
            effects.PlayOneShot(clip, sound is Sound.Click or Sound.Toggle or Sound.WindowOpen or Sound.WindowClose ? plan.clickVolume : plan.effectsVolume);
        }

        public void Dispose()
        {
            model.VolumeChanged -= ApplyVolume;
            if (music) Object.Destroy(music.gameObject);
            if (effects) Object.Destroy(effects.gameObject);
            if (ownedListener) Object.Destroy(ownedListener);
            if (tune) Object.Destroy(tune);
        }
    }
}
