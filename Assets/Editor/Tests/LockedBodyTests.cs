using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace LDrawImport.Tests
{
    public class LockedBodyTests
    {
        static LockedBody.Piece At(Vector3 position) => new LockedBody.Piece { position = position };

        [Test]
        public void NearestPiecePicksThePieceWhoseCentreIsClosest()
        {
            var pieces = new List<LockedBody.Piece>
            {
                At(new Vector3(0f, 0f, 0f)),
                At(new Vector3(0.1f, 0f, 0f)),
                At(new Vector3(0f, 0f, 0.1f)),
            };

            Assert.AreEqual(1, LockedBody.NearestPiece(pieces, new Vector3(0.09f, 0.01f, 0f)));
            Assert.AreEqual(2, LockedBody.NearestPiece(pieces, new Vector3(0f, 0f, 0.12f)));
        }

        [Test]
        public void NearestPieceReturnsMinusOneWhenThereAreNoPieces()
        {
            Assert.AreEqual(-1, LockedBody.NearestPiece(new List<LockedBody.Piece>(), Vector3.zero));
        }
    }
}
