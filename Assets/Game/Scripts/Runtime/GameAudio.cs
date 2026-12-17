using UnityEngine;

namespace TrashEmpire
{
    internal enum MusicZone { City, Market, Park, Playground }
    internal enum Sound { Click, Sale, Upgrade, Restored, Bottle, Glass, Cardboard, Product, Crusher, PressFeed, PressReady, Install }

    internal interface IGameAudio
    {
        void SetMusic(MusicZone zone);
        void Play(Sound sound);
    }

    internal sealed class GameAudio : IGameAudio, System.IDisposable
    {
        readonly AudioPlan plan;
        readonly AudioSource music, effects;
        readonly AudioListener ownedListener;
        readonly float[] next = new float[System.Enum.GetValues(typeof(Sound)).Length];

        [VContainer.Inject]
        public GameAudio(Camera camera, AudioPlan plan)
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
        }

        public void SetMusic(MusicZone zone)
        {
            var track = zone switch
            {
                MusicZone.Market => plan.market,
                MusicZone.Park => plan.park,
                MusicZone.Playground => plan.playground,
                _ => plan.city
            };
            if (!track) track = plan.city;
            music.volume = plan.musicVolume;
            if (music.clip == track) return;
            music.Stop();
            music.clip = track;
            if (track) music.Play();
        }

        public void Play(Sound sound)
        {
            var clip = sound switch
            {
                Sound.Click => plan.click,
                Sound.Sale => plan.sale,
                Sound.Upgrade => plan.upgrade,
                Sound.Restored => plan.restored,
                Sound.Bottle => plan.bottle,
                Sound.Glass => plan.glass,
                Sound.Cardboard => plan.cardboard,
                Sound.Product => plan.product,
                Sound.Crusher => plan.crusher,
                Sound.PressFeed => plan.pressFeed,
                Sound.PressReady => plan.pressReady,
                Sound.Install => plan.install,
                _ => null
            };
            if (!clip || Time.unscaledTime < next[(int)sound]) return;
            next[(int)sound] = Time.unscaledTime + plan.repeatDelay;
            effects.PlayOneShot(clip, sound == Sound.Click ? plan.clickVolume : plan.effectsVolume);
        }

        public void Dispose()
        {
            if (music) Object.Destroy(music.gameObject);
            if (effects) Object.Destroy(effects.gameObject);
            if (ownedListener) Object.Destroy(ownedListener);
        }
    }
}
