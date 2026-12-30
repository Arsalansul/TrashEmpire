using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using NUnit.Framework;
using TrashEmpire.Editor;

namespace TrashEmpire.Tests
{
    public sealed class WebReleaseTests
    {
        string mount;

        [SetUp]
        public void SetUp() => mount = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;

        [TearDown]
        public void TearDown() => Directory.Delete(mount, true);

        [Test]
        public void WebStorageReadsExistingFilesWithoutMigration()
        {
            var root = Directory.CreateDirectory(Path.Combine(mount, "arsalansul-trash-empire")).FullName;
            File.WriteAllText(Path.Combine(root, "city-v1.json"), "existing");
            File.WriteAllText(Path.Combine(root, "language.txt"), "ru");
            ISaveStorage storage = new WebGLSaveStorage(mount);
            Assert.AreEqual("existing", storage.Read(CityStorage.Progress, s => s == "existing"));
            Assert.AreEqual("ru", storage.Read(CityStorage.Language, s => s == "ru"));
        }

        [Test]
        public void NativeStorageImportsOnceAndRecoversBackup()
        {
            var old = new FileSaveStorage(Path.Combine(mount, "old"));
            old.Write(CityStorage.Progress, "original");
            ISaveStorage storage = new FileSaveStorage(mount, old);
            Assert.AreEqual("original", storage.Read(CityStorage.Progress, s => s == "original"));
            old.Write(CityStorage.Progress, "obsolete");
            storage.Write(CityStorage.Progress, "broken");
            Assert.AreEqual("original", new FileSaveStorage(mount).Read(CityStorage.Progress, s => s != "broken"));
        }

        [Test]
        public void AndroidWriteFailureDoesNotReportSuccessWithStalePrimary()
        {
            var old = new FileSaveStorage(Path.Combine(mount, "legacy"));
            old.Write(CityStorage.Progress, "old");
            var storage = new AndroidSaveStorage(mount, old);
            Assert.AreEqual("old", storage.Read(CityStorage.Progress, s => true));
            Directory.CreateDirectory(Path.Combine(mount, "city-v1.json.tmp"));
            Assert.Catch(() => storage.Write(CityStorage.Progress, "new"));
            Assert.AreEqual("old", old.Read(CityStorage.Progress, s => true));
        }

        [Test]
        public void RepeatedPauseNotificationsResumeOnlyOnce()
        {
            var lifecycle = new UnityLifecycle();
            int resumes = 0, pauses = 0, quits = 0;
            lifecycle.ActiveChanged += active => { if (active) resumes++; else pauses++; };
            lifecycle.Quitting += () => quits++;
            lifecycle.SetActive(true);
            lifecycle.SetActive(false);
            lifecycle.SetActive(false);
            Assert.IsFalse(lifecycle.Active);
            lifecycle.SetActive(true);
            lifecycle.SetActive(true);
            lifecycle.Quit();
            Assert.AreEqual((1, 1, 1), (resumes, pauses, quits));
        }

        [Test]
        public void WebSavePreservesPartlyInstalledCarouselAndMixedBag()
        {
            var bag=new Backpack();
            bag.Add(Cargo.Cardboard);
            for(int i=0;i<3;i++) bag.Add(Cargo.Block);
            var state=new ShiftSnapshot {
                workshop=new Workshop { installed=2,cleared=new[]{true,false} },
                count=bag.Count,contents=bag.Capture(),cargo=bag.Primary
            };
            var storage=new WebGLSaveStorage(mount);
            storage.Write(CityStorage.Progress,UnityEngine.JsonUtility.ToJson(state));
            var json=new WebGLSaveStorage(mount).Read(CityStorage.Progress,s=>!string.IsNullOrEmpty(s));
            var loaded=UnityEngine.JsonUtility.FromJson<ShiftSnapshot>(json);
            var restored=new Backpack();
            restored.Restore(loaded);
            Assert.AreEqual(2,loaded.workshop.installed);
            Assert.AreEqual(1,loaded.workshop.Clean);
            Assert.AreEqual(3,restored[Cargo.Block]);
            Assert.AreEqual(1,restored[Cargo.Cardboard]);
        }

        [Test]
        public void ImportsBothWebPrefsFromOldUrlAndKeepsOriginal()
        {
            var old = Directory.CreateDirectory(Path.Combine(mount, Guid.NewGuid().ToString("N")));
            var file = Path.Combine(old.FullName, "PlayerPrefs");
            string json = new string('x', 400);
            using (var writer = new BinaryWriter(File.Create(file)))
            {
                writer.Write(Encoding.ASCII.GetBytes("UnityPrf"));
                writer.Write(new byte[8]);
                writer.Write(CityStorage.Progress);
                writer.Write((byte)128);
                writer.Write(json.Length);
                writer.Write(Encoding.ASCII.GetBytes(json));
                writer.Write(CityStorage.Language);
                writer.Write("en");
            }
            var store = new WebGLSaveStorage(mount);
            Assert.AreEqual(json, store.Read(CityStorage.Progress, s => s == json));
            Assert.AreEqual("en", store.Read(CityStorage.Language, s => s == "en"));
            store.Write(CityStorage.Progress, "new");
            Assert.AreEqual("new", new WebGLSaveStorage(mount).Read(CityStorage.Progress, s => !string.IsNullOrEmpty(s)));
            Assert.IsTrue(File.Exists(file));
        }

        [Test]
        public void InvalidCurrentFileFallsBackToLastGoodSave()
        {
            var store = new WebGLSaveStorage(mount);
            store.Write(CityStorage.Progress, "first");
            store.Write(CityStorage.Progress, "second");
            store.Write(CityStorage.Progress, "invalid");
            Assert.AreEqual("second", store.Read(CityStorage.Progress, s => s != "invalid"));
        }

        [TestCase("// config.autoSyncPersistentDataPath = true;")]
        [TestCase("createUnityInstance(document.querySelector(\"#unity-canvas\"), {")]
        public void SyncIsEnabledOnce(string template)
        {
            string patched = WebSaveSync.EnableSync(template);
            StringAssert.Contains("true", patched);
            Assert.AreEqual(patched, WebSaveSync.EnableSync(patched));
        }

        [Test]
        public void ExplicitLanguageOverridesSdkAndAutoSelectionIsNotSaved()
        {
            var config=UnityEditor.AssetDatabase.LoadAssetAtPath<ShiftConfig>("Assets/Game/Configs/Shift.asset");
            var storage=new WebGLSaveStorage(mount);
            GameText Launch(string lang)=>new GameText(config,storage,new YandexSdk(false,null,null,lang));
            const string ru="Настройки", en="Settings";
            foreach(var lang in new[]{"en","tr","de"}) Assert.AreEqual(en,Launch(lang)["settings"]);
            foreach(var lang in new[]{"ru","be","kk","uk","uz",null}) Assert.AreEqual(ru,Launch(lang)["settings"]);
            Assert.IsNull(storage.Read(CityStorage.Language,s=>!string.IsNullOrEmpty(s)));
            Launch("ru").Toggle();
            Assert.AreEqual(en,Launch("ru")["settings"]);
            Assert.AreEqual(en,new GameText(config,storage,new LocalPlatform())["settings"]);
        }

        [Test]
        public void StoreSwitchPreservesOtherSymbolsAndIncrementsVersion()
        {
            var symbols = StoreBuildWindow.SelectSymbols(new[] { "ITCH", "GAME" }, StoreBuildWindow.Store.Yandex);
            CollectionAssert.AreEqual(new[] { "GAME", "YANDEX", "PAY_YANDEX", "ADS_YANDEX" }, symbols);
            Assert.AreEqual("1.2.4", StoreBuildWindow.NextVersion("1.2.3", StoreBuildWindow.Increment.Patch));
            Assert.AreEqual("1.3.0", StoreBuildWindow.NextVersion("1.2.3", StoreBuildWindow.Increment.Minor));
            Assert.AreEqual("2.0.0", StoreBuildWindow.NextVersion("1.2.3", StoreBuildWindow.Increment.Major));
        }

        [Test]
        public void ItchPresetDisablesPaymentsAndAdsAndClearsStaleProviders()
        {
            var current = new[] { "GAME", "YANDEX", "PAY_YANDEX", "ADS_YANDEX", "ADS_TEST", "ADS_ITCH", "PAY_ITCH" };
            var itch = StoreBuildWindow.SelectSymbols(current, StoreBuildWindow.Store.Itch);
            CollectionAssert.AreEqual(new[] { "GAME", "ITCH", "PAY_NONE", "ADS_NONE" }, itch);
            Assert.True(StoreBuildWindow.MatchesStore(itch, StoreBuildWindow.Store.Itch));
            Assert.False(StoreBuildWindow.MatchesStore(new[] { "ITCH", "PAY_NONE" }, StoreBuildWindow.Store.Itch));
            Assert.False(StoreBuildWindow.MatchesStore(new[] { "ITCH", "PAY_NONE", "ADS_NONE", "ADS_TEST" }, StoreBuildWindow.Store.Itch));
            CollectionAssert.AreEqual(itch, StoreBuildWindow.SelectSymbols(itch, StoreBuildWindow.Store.Itch));
            CollectionAssert.AreEqual(new[] { "GAME", "YANDEX", "PAY_YANDEX", "ADS_YANDEX" },
                StoreBuildWindow.SelectSymbols(itch, StoreBuildWindow.Store.Yandex));
        }

        [Test]
        public void YandexReplacesDisabledProvidersAndLoadsSdkOnce()
        {
            var current = new[] { "GAME", "PAY_YANDEX", "ADS_NONE", "YANDEX" };
            var preset=StoreBuildWindow.SelectSymbols(current, StoreBuildWindow.Store.Yandex);
            CollectionAssert.AreEqual(new[] { "GAME", "YANDEX", "PAY_YANDEX", "ADS_YANDEX" },preset);
            Assert.True(StoreBuildWindow.MatchesStore(preset, StoreBuildWindow.Store.Yandex));
            Assert.False(StoreBuildWindow.MatchesStore(current, StoreBuildWindow.Store.Yandex));
            string html=WebSaveSync.EnableYandex("<head></head><script>script.onload = () => {createUnityInstance();}</script>");
            StringAssert.Contains("sdk.environment.i18n.lang",html);
            Assert.That(html.IndexOf("await Promise.race",StringComparison.Ordinal),Is.InRange(0,html.IndexOf("createUnityInstance",StringComparison.Ordinal)));
            StringAssert.Contains("src=\"/sdk.js\"",html);
            Assert.AreEqual(html,WebSaveSync.EnableYandex(html));
        }

        [Test]
        public void WebShaderOverridesAreScopedToTheBuild()
        {
            const string path="Assets/Settings/UniversalRenderPipelineGlobalSettings.asset";
            var asset=UnityEditor.AssetDatabase.LoadMainAssetAtPath(path);
            string[] Shaders()
            {
                using var settings=new UnityEditor.SerializedObject(asset);
                var p=settings.GetIterator();
                var names=new System.Collections.Generic.List<string>();
                while(p.Next(true))
                    if(p.propertyType==UnityEditor.SerializedPropertyType.ObjectReference &&
                       p.objectReferenceValue is UnityEngine.Shader shader)
                        names.Add(shader.name);
                return names.ToArray();
            }
            var original=Shaders();
            using(new WebShaderScope())
            {
                var web=Shaders();
                CollectionAssert.Contains(web,"Hidden/TrashEmpire/WebCopy");
                CollectionAssert.Contains(web,"Hidden/TrashEmpire/WebStencilDither");
                CollectionAssert.DoesNotContain(web,"Hidden/CoreSRP/CoreCopy");
                CollectionAssert.DoesNotContain(web,"Hidden/Universal Render Pipeline/StencilDitherMaskSeed");
            }
            CollectionAssert.AreEquivalent(original,Shaders());
        }

        [Test]
        public void WebArchiveHasIndexAndAddressablesAtRoot()
        {
            var root = Directory.CreateDirectory(Path.Combine(mount, "release")).FullName;
            Directory.CreateDirectory(Path.Combine(root, "StreamingAssets", "aa"));
            File.WriteAllText(Path.Combine(root, "index.html"), "html");
            File.WriteAllText(Path.Combine(root, "StreamingAssets", "aa", "settings.json"), "{}");
            StoreBuildWindow.Package(root);
            using var archive = ZipFile.OpenRead(root + ".zip");
            Assert.NotNull(archive.GetEntry("index.html"));
            Assert.NotNull(archive.GetEntry("StreamingAssets/aa/settings.json"));
        }
    }
}
