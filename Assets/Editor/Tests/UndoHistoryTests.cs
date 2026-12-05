using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace LDrawImport.Tests
{
    public class UndoHistoryTests
    {
        readonly List<GameObject> _objects = new List<GameObject>();

        Brick NewBrick(string name)
        {
            var go = new GameObject(name);
            _objects.Add(go);
            return go.AddComponent<Brick>();
        }

        [SetUp]
        public void SetUp() => UndoHistory.Clear();

        [TearDown]
        public void TearDown()
        {
            UndoHistory.Clear();
            foreach (GameObject go in _objects)
            {
                if (go != null)
                    Object.DestroyImmediate(go);
            }
            _objects.Clear();
        }

        [Test]
        public void TrashedStepSurvivesAnUnrelatedRemoval()
        {
            Brick root = NewBrick("root");
            Brick other = NewBrick("other");
            UndoHistory.Step step = UndoHistory.RecordMove(new[] { root });
            UndoHistory.MarkTrashed(step, root, new[] { root });
            root.gameObject.SetActive(false);

            UndoHistory.ForgetBricks(new[] { other });

            Assert.IsTrue(UndoHistory.CanUndo);
        }

        [Test]
        public void StepReferencingARemovedBrickIsDropped()
        {
            Brick brick = NewBrick("brick");
            UndoHistory.RecordMove(new[] { brick });

            UndoHistory.ForgetBricks(new[] { brick });

            Assert.IsFalse(UndoHistory.CanUndo);
        }

        [Test]
        public void TrashedStepIsDroppedWhenItsRootIsRemoved()
        {
            Brick root = NewBrick("root");
            UndoHistory.Step step = UndoHistory.RecordMove(new[] { root });
            UndoHistory.MarkTrashed(step, root, new[] { root });
            root.gameObject.SetActive(false);

            UndoHistory.ForgetBricks(new[] { root });

            Assert.IsFalse(UndoHistory.CanUndo);
        }

        [Test]
        public void UndoingFinishLeavesEveryBrickOnItsOwn()
        {
            Brick one = NewBrick("one");
            Brick two = NewBrick("two");
            Brick.BondTogether(new[] { one, two });
            UndoHistory.RecordUnbond(new[] { one, two }, "finishing the model");

            Assert.AreEqual("finishing the model", UndoHistory.Undo());
            Assert.IsNull(one.CurrentBond);
            Assert.IsNull(two.CurrentBond);
        }

        [Test]
        public void UndoingSeparateRestoresTheBond()
        {
            Brick one = NewBrick("one");
            Brick two = NewBrick("two");
            Brick.BondTogether(new[] { one, two });
            Brick.Bond bond = one.CurrentBond;
            UndoHistory.RecordMove(new[] { one, two }, "separating the model");
            one.LeaveBond();
            two.LeaveBond();

            Assert.AreEqual("separating the model", UndoHistory.Undo());
            Assert.AreSame(bond, one.CurrentBond);
            Assert.AreSame(bond, two.CurrentBond);
        }

        [Test]
        public void UndoingALockBringsBackTheHiddenBrick()
        {
            Brick original = NewBrick("original");
            Brick body = NewBrick("body");
            original.SetLockedSection(3);

            UndoHistory.Step step = UndoHistory.BeginLock();
            UndoHistory.NoteSection(step, original);
            original.SetLockedSection(4);
            UndoHistory.Hide(step, original);
            UndoHistory.NoteCreated(step, body);
            UndoHistory.CommitLock(step, "locking 1 piece");

            Assert.IsFalse(original.gameObject.activeSelf);
            Assert.AreEqual("locking 1 piece", UndoHistory.Undo());
            Assert.IsTrue(original.gameObject.activeSelf);
            Assert.AreEqual(3, original.LockedSection);
            Assert.IsTrue(body == null);
        }

        [Test]
        public void StoringALockCreatedBrickCommitsTheLock()
        {
            Brick original = NewBrick("original");
            Brick created = NewBrick("created");

            UndoHistory.Step step = UndoHistory.BeginLock();
            UndoHistory.Hide(step, original);
            UndoHistory.NoteCreated(step, created);
            UndoHistory.CommitLock(step, "unlocking 1 piece");

            UndoHistory.ForgetCreated(created);

            Assert.IsFalse(UndoHistory.CanUndo);
            Assert.IsTrue(original == null);
            Assert.IsNotNull(created);
        }

        [Test]
        public void StoringALockCreatedBrickAlsoDropsTheLocksItCameFrom()
        {
            Brick original = NewBrick("original");
            Brick middle = NewBrick("middle");
            Brick created = NewBrick("created");

            UndoHistory.Step first = UndoHistory.BeginLock();
            UndoHistory.Hide(first, original);
            UndoHistory.NoteCreated(first, middle);
            UndoHistory.CommitLock(first, "unlocking 1 piece");

            UndoHistory.Step second = UndoHistory.BeginLock();
            UndoHistory.Hide(second, middle);
            UndoHistory.NoteCreated(second, created);
            UndoHistory.CommitLock(second, "locking 1 piece");

            UndoHistory.ForgetCreated(created);

            Assert.IsFalse(UndoHistory.CanUndo);
            Assert.IsTrue(original == null);
            Assert.IsTrue(middle == null);
            Assert.IsNotNull(created);
        }
    }
}
