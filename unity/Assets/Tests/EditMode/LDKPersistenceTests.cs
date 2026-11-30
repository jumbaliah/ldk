using System.Collections.Generic;
using LDK;
using NUnit.Framework;

namespace LDK.Tests
{
    // Every test runs against an in-memory store, so the player's real Editor save
    // (PlayerPrefs) is never read or overwritten.
    public class LDKPersistenceTests
    {
        private sealed class MemoryStore : LDKPersistence.IStore
        {
            public readonly Dictionary<string, string> Values = new Dictionary<string, string>();
            public int Flushes;
            public string Get(string key) { string v; return Values.TryGetValue(key, out v) ? v : ""; }
            public void Set(string key, string value) { Values[key] = value; }
            public void Flush() { Flushes++; }
        }

        private LDKPersistence.IStore realStore;
        private MemoryStore store;

        [SetUp]
        public void UseMemoryStore()
        {
            realStore = LDKPersistence.Store;
            store = new MemoryStore();
            LDKPersistence.Store = store;
        }

        [TearDown]
        public void RestoreRealStore()
        {
            LDKPersistence.Store = realStore;
        }

        [Test]
        public void EmptyStore_GivesAFreshSave()
        {
            LDKSave save = LDKPersistence.Load();
            Assert.AreEqual(3, save.schema);
            Assert.AreEqual(320L, save.coins);
            CollectionAssert.AreEqual(new[] { 1, 1, 1, 1, 1, 1, 1 }, save.upgradeLevels);
        }

        [Test]
        public void SaveThenLoad_RoundTripsProgress()
        {
            LDKSave save = new LDKSave { coins = 4321, bestYards = 777, totalYards = 4000, swings = 12, perfects = 3, selectedWorld = 1, reducedMotion = true, soundOn = false };
            save.upgradeLevels[(int)UpgradeType.Power] = 6;
            LDKPersistence.Save(save);
            Assert.AreEqual(1, store.Flushes);

            LDKSave loaded = LDKPersistence.Load();
            Assert.AreEqual(4321L, loaded.coins);
            Assert.AreEqual(777, loaded.bestYards);
            Assert.AreEqual(4000L, loaded.totalYards);
            Assert.AreEqual(12, loaded.swings);
            Assert.AreEqual(3, loaded.perfects);
            Assert.AreEqual(1, loaded.selectedWorld);
            Assert.AreEqual(6, loaded.upgradeLevels[(int)UpgradeType.Power]);
            Assert.IsTrue(loaded.reducedMotion);
            Assert.IsFalse(loaded.soundOn);
        }

        [Test]
        public void Save_KeepsThePreviousSaveAsBackup()
        {
            LDKPersistence.Save(new LDKSave { coins = 111 });
            LDKPersistence.Save(new LDKSave { coins = 222 });
            LDKSave backup;
            Assert.IsTrue(LDKPersistence.TryRead(store.Get(LDKPersistence.Backup), out backup));
            Assert.AreEqual(111L, backup.coins);
        }

        [Test]
        public void CorruptPrimary_FallsBackToBackup()
        {
            LDKPersistence.Save(new LDKSave { coins = 111 });
            LDKPersistence.Save(new LDKSave { coins = 222 });
            store.Values[LDKPersistence.Primary] = "{ not valid json";
            Assert.AreEqual(111L, LDKPersistence.Load().coins);
        }

        [Test]
        public void UnknownSchema_IsNotLoadedAsV3()
        {
            store.Values[LDKPersistence.Primary] = "{\"schema\":4,\"coins\":999}";
            Assert.AreEqual(320L, LDKPersistence.Load().coins, "no backup: fresh save instead of misreading v4 data");
        }

        [Test]
        public void TamperedValues_AreClampedOnLoad()
        {
            store.Values[LDKPersistence.Primary] = "{\"schema\":3,\"coins\":-500,\"upgradeLevels\":[99,0,3,1,1,1,1]}";
            LDKSave loaded = LDKPersistence.Load();
            Assert.AreEqual(0L, loaded.coins);
            Assert.AreEqual(LDKRules.MaxUpgradeLevel, loaded.upgradeLevels[0]);
            Assert.AreEqual(1, loaded.upgradeLevels[1]);
            Assert.AreEqual(3, loaded.upgradeLevels[2]);
        }
    }
}
