using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hidden.Tests.Game
{
    public class LevelViewTests
    {
        static readonly Vector3 DoorAt = new Vector3(3.5f, 10.5f);

        LevelView view;

        [SetUp]
        public void Open()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            view = Object.FindAnyObjectByType<LevelView>(FindObjectsInactive.Include);
        }

        SpriteRenderer[] Named(string name) => view.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.name == name).ToArray();

        [Test]
        public void AHeavyDoor_IsDrawnShut_AndOpen()
        {
            view.Build(GridMap.Parse(LevelBuilder.Together().map));
            Assert.AreEqual((1, 2, 0), (Named("Door").Length, Named("DoorBar").Length, Named("DoorOpen").Length));
            Bounds cell = new Bounds(DoorAt, new Vector3(1.01f, 1.01f, 1f));
            foreach (SpriteRenderer part in Named("Door").Concat(Named("DoorBar")))
                Assert.IsTrue(cell.Contains(part.bounds.min) && cell.Contains(part.bounds.max), part.name + " stays in its cell");
            Assert.IsTrue(Named("Top").Any(r => (Vector2)r.transform.localPosition == (Vector2)DoorAt), "it stands in the wall");

            view.Build(GridMap.Parse(LevelBuilder.Together().map, true));
            Assert.AreEqual((0, 0, 1), (Named("Door").Length, Named("DoorBar").Length, Named("DoorOpen").Length));
            Assert.Less(Named("DoorOpen")[0].bounds.size.x, 0.3f, "the way through stays free");
            Assert.IsFalse(Named("Top").Any(r => (Vector2)r.transform.localPosition == (Vector2)DoorAt));
        }

        [Test]
        public void ALevelWithoutOne_DrawsNone()
        {
            view.Build(GridMap.Parse(LevelBuilder.Level01().map));
            Assert.AreEqual(0, Named("Door").Length + Named("DoorBar").Length + Named("DoorOpen").Length);
        }
    }
}
