using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace LDrawImport.Tests
{
    public class BrickGroupTests
    {
        readonly List<GameObject> _objects = new List<GameObject>();

        Brick NewBrick(Vector3 position)
        {
            var go = new GameObject("Test Brick");
            _objects.Add(go);
            Brick brick = go.AddComponent<Brick>();
            brick.transform.position = position;
            brick.Rebuild();
            return brick;
        }

        [SetUp]
        public void SetUp()
        {
            Brick.Held.Clear();
            UndoHistory.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Brick.Held.Clear();
            UndoHistory.Clear();
            foreach (GameObject go in _objects)
            {
                if (go != null)
                    Object.DestroyImmediate(go);
            }
            _objects.Clear();
        }

        [Test]
        public void WholeModelFindsBricksPluggedIntoEachOther()
        {
            Brick bottom = NewBrick(Vector3.zero);
            Brick top = NewBrick(new Vector3(0f, Brick.PlateHeight * 3f, 0f));

            Assert.AreEqual(2, bottom.WholeModel().Count);
            Assert.AreEqual(2, top.WholeModel().Count);
        }

        [Test]
        public void WholeModelLeavesDisconnectedBricksOut()
        {
            Brick one = NewBrick(Vector3.zero);
            NewBrick(new Vector3(0.1f, 0f, 0f));

            List<Brick> model = one.WholeModel();

            Assert.AreEqual(1, model.Count);
            Assert.AreSame(one, model[0]);
        }

        [Test]
        public void WholeModelIncludesBondedBricks()
        {
            Brick one = NewBrick(Vector3.zero);
            Brick two = NewBrick(new Vector3(0.1f, 0f, 0f));
            Brick.BondTogether(new[] { one, two });

            Assert.AreEqual(2, one.WholeModel().Count);
        }
    }
}
