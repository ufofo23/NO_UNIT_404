using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using NO404.Cases;
using NO404.Core;

namespace NO404.Tests
{
    /// <summary>
    /// The developer start's hand-picked randoms: a night whose random slots are named by a
    /// tester instead of drawn.
    ///
    /// What has to hold is the same as for dev.mainonly. The pick replaces the random slots and
    /// nothing else, it never leaves the shift holding a case that cannot start, and it spends
    /// none of the seed, so the campaign's other nights are the ones it would have dealt.
    /// </summary>
    public sealed class DevQuestPickTests
    {
        readonly List<CaseDefinition> _made = new List<CaseDefinition>();

        [SetUp]
        public void SetUp()
        {
            TestServices.Ensure();
            ServiceHub.ResetPlaythrough();
            EventBus.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            // A static switch: left on, it would decide the next test's night.
            DevQuestPick.Clear();
            MainOnlyMode.Set(false);
            EventBus.Clear();

            for (int i = 0; i < _made.Count; i++)
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);

            _made.Clear();
        }

        CaseDefinition Quest(string id, int night, QuestType type, bool main = false, bool story = false,
                             string mutex = null)
        {
            var def = ScriptableObject.CreateInstance<CaseDefinition>();
            def.caseId = id;
            def.nightIndex = night;
            def.questType = type;
            def.isFixedMain = main;
            def.isFixedStory = story;
            def.mutexGroup = mutex;
            def.baseWeight = 100;
            def.estimatedMinutes = 6f;
            _made.Add(def);
            return def;
        }

        List<CaseDefinition> BuildPool(int night)
        {
            var pool = new List<CaseDefinition>
            {
                Quest("N" + night + "-M01", night, QuestType.Main, main: true),
                Quest("N" + night + "-R01", night, QuestType.Normal, story: true)
            };

            for (int i = 0; i < 4; i++) pool.Add(Quest("N" + night + "-NRM" + i, night, QuestType.Normal));
            for (int i = 0; i < 3; i++) pool.Add(Quest("N" + night + "-MIX" + i, night, QuestType.Mixed));
            for (int i = 0; i < 4; i++) pool.Add(Quest("N" + night + "-ANM" + i, night, QuestType.Anomaly));
            pool.Add(Quest("N" + night + "-CON0", night, QuestType.Consequence, mutex: "pump"));
            pool.Add(Quest("N" + night + "-CON1", night, QuestType.Consequence, mutex: "pump"));

            return pool;
        }

        static NightPoolService.Conditions Healthy
        {
            get { return new NightPoolService.Conditions { Hp = 100, San = 100 }; }
        }

        List<string> DrawNight(int seed, int night)
        {
            var service = new NightPoolService();
            service.BeginCampaign(seed);
            return new List<string>(service.SelectForNight(night, BuildPool(night), Healthy));
        }

        [Test]
        public void PicksReplaceTheRandomSlotsInTheOrderGiven()
        {
            DevQuestPick.Set(2, new[] { "N2-ANM3", "N2-NRM0" });

            var drawn = DrawNight(4242, 2);

            CollectionAssert.AreEqual(new[] { "N2-M01", "N2-R01", "N2-ANM3", "N2-NRM0" }, drawn,
                                      "main and story placed, then exactly the picks, in order");
        }

        [Test]
        public void APickThatIsNotARandomOfTheNightIsLeftOut()
        {
            // The main, another night's quest and an unknown id. None of them can fill a random
            // slot tonight, and holding one would hold the night's queue forever.
            DevQuestPick.Set(2, new[] { "N2-M01", "N3-ANM0", "NOPE", "N2-MIX1" });

            var drawn = DrawNight(4242, 2);

            CollectionAssert.AreEqual(new[] { "N2-M01", "N2-R01", "N2-MIX1" }, drawn);
        }

        [Test]
        public void TwoPicksFromOneMutexGroupKeepOnlyTheFirst()
        {
            DevQuestPick.Set(5, new[] { "N5-CON1", "N5-CON0" });

            var drawn = DrawNight(77, 5);

            CollectionAssert.Contains(drawn, "N5-CON1");
            CollectionAssert.DoesNotContain(drawn, "N5-CON0", "the pool never runs both halves of a mutex");
        }

        [Test]
        public void PicksOnlyApplyToTheirOwnNight()
        {
            var normal = DrawNight(4242, 3);

            DevQuestPick.Set(2, new[] { "N2-ANM3" });
            var stillNormal = DrawNight(4242, 3);

            CollectionAssert.AreEqual(normal, stillNormal, "night 3 was not picked and must draw as usual");
        }

        [Test]
        public void PickingSpendsNoneOfTheSeed()
        {
            var before = DrawNight(9001, 4);

            DevQuestPick.Set(4, new[] { "N4-NRM2" });
            DrawNight(9001, 4);
            DevQuestPick.Clear();

            CollectionAssert.AreEqual(before, DrawNight(9001, 4), "the seed is unspent");
        }

        [Test]
        public void MainOnlyStillWinsOverPicks()
        {
            MainOnlyMode.Set(true);
            DevQuestPick.Set(2, new[] { "N2-ANM3" });

            CollectionAssert.AreEqual(new[] { "N2-M01" }, DrawNight(4242, 2));
        }

        [Test]
        public void NoPicksMeansTheNormalDraw()
        {
            var normal = DrawNight(31, 2);

            DevQuestPick.Set(2, new string[0]);

            Assert.IsFalse(DevQuestPick.Active);
            CollectionAssert.AreEqual(normal, DrawNight(31, 2));
        }
    }
}
