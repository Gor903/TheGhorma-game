using System;
using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Tests.Game
{
    public class FigurePictureTests
    {
        const float Unit = 8f;
        const float Eps = 1e-2f;
        static readonly AnimConfig Anim = new AnimConfig();

        GameObject holder;
        PrisonerArt art;

        [SetUp]
        public void SetUp()
        {
            holder = new GameObject("Holder", typeof(RectTransform));
            art = AssetDatabase.LoadAssetAtPath<ShopArtSet>(FigureArtBuilder.ShopSetPath).prisoner;
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(holder);

        static Look Dressed(params string[] ids)
        {
            Look look = Look.Default;
            foreach (string id in ids)
            {
                Assert.IsTrue(Catalogue.TryGet(id, out ItemDef item), id);
                look = look.With(item);
            }
            return look;
        }

        FigurePicture Show(Facing4 facing, params string[] ids)
        {
            var picture = new FigurePicture(holder.transform, "Figure", Anim);
            picture.Resize(Unit);
            picture.Show(art.Dress(Dressed(ids)), facing);
            return picture;
        }

        static Image Part(FigurePicture picture, object part)
        {
            Transform found = picture.Root.Find(part.ToString());
            Assert.IsNotNull(found, "no picture of " + part);
            return found.GetComponent<Image>();
        }

        [Test]
        public void Parts_SitWhereTheRigPutsThem([Values] Facing4 facing)
        {
            FigurePicture picture = Show(facing);
            var body = new PartPlacement[FigureRig.PartCount];
            FigureRig.Solve(FigurePicture.Pose, facing, Anim, body);

            foreach (FigurePart part in Enum.GetValues(typeof(FigurePart)))
            {
                if (part == FigurePart.Lens) continue;
                RectTransform rect = Part(picture, part).rectTransform;
                PartPlacement p = body[(int)part];
                Assert.AreEqual(p.X * Unit, rect.anchoredPosition.x, Eps, part + " x");
                Assert.AreEqual(p.Y * Unit, rect.anchoredPosition.y, Eps, part + " y");
                Assert.AreEqual(p.ScaleX, rect.localScale.x, Eps, part + " mirroring");
                Assert.AreEqual(p.ScaleY, rect.localScale.y, Eps, part + " length");
                Assert.AreEqual(0f, Mathf.DeltaAngle(p.Rotation, rect.localEulerAngles.z), Eps, part + " turn");
            }
            Assert.IsNull(picture.Root.Find(FigurePart.Lens.ToString()), "the prisoner has no torch");
        }

        [Test]
        public void AGivenPose_IsDrawnInsteadOfTheStandingOne()
        {
            var picture = new FigurePicture(holder.transform, "Figure", Anim);
            picture.Resize(Unit);
            picture.Show(art.Dress(Dressed()), Facing4.Front, ClipLibrary.Cheer);
            var body = new PartPlacement[FigureRig.PartCount];
            FigureRig.Solve(ClipLibrary.Cheer, Facing4.Front, Anim, body);

            RectTransform arm = Part(picture, FigurePart.NearArm).rectTransform;

            Assert.AreEqual(body[(int)FigurePart.NearArm].ScaleY, arm.localScale.y, Eps);
            Assert.Less(arm.localScale.y, 0f, "the arm is up");

            picture.Show(art.Dress(Dressed()), Facing4.Front);
            Assert.Greater(Part(picture, FigurePart.NearArm).rectTransform.localScale.y, 0f, "no pose means standing again");
        }

        [Test]
        public void Right_IsTheMirrorOfLeft()
        {
            Assert.AreEqual(-1f, Part(Show(Facing4.Right), FigurePart.Head).rectTransform.localScale.x, Eps);
        }

        [Test]
        public void ASprite_KeepsItsPivotAndSize()
        {
            Image leg = Part(Show(Facing4.Front), FigurePart.NearLeg);

            Assert.AreEqual("outfit_classic_nearLeg", leg.sprite.name);
            Assert.AreEqual(new Vector2(0.5f, 1f), leg.rectTransform.pivot, "a leg hangs from the middle of its top");
            Assert.AreEqual(8f * Unit, leg.rectTransform.sizeDelta.x, Eps);
            Assert.AreEqual(30f * Unit, leg.rectTransform.sizeDelta.y, Eps);
        }

        [Test]
        public void SiblingOrder_IsTheDrawOrder([Values] Facing4 facing)
        {
            FigurePicture picture = Show(facing, "cap_red", "extra_gold_chain", "extra_gold_bracelet", "extra_prayer_beads", "extra_gold_earring", "extra_sunglasses");
            FigurePart[] order = FigureRig.DrawOrder(facing);
            var expected = new List<(int Order, string Name)>();
            for (int rank = 0; rank < order.Length; rank++)
                if (order[rank] != FigurePart.Lens) expected.Add((rank * WearRig.OrdersPerPart, order[rank].ToString()));
            foreach (WearLayer layer in Enum.GetValues(typeof(WearLayer)))
                expected.Add((Array.IndexOf(order, WearRig.PartOf(layer, facing)) * WearRig.OrdersPerPart + WearRig.OrderOffset(layer), layer.ToString()));

            string[] actual = picture.Root.Cast<Transform>().Select(t => t.name).ToArray();

            Assert.AreEqual(expected.Count, actual.Length);
            int last = int.MinValue;
            foreach (string name in actual)
            {
                int at = expected.Single(e => e.Name == name).Order;
                Assert.GreaterOrEqual(at, last, name + " is drawn too early");
                last = at;
            }
        }

        [Test]
        public void OnlyWhatIsWornAndInSight_IsDrawn_AndNothingTakesATouch()
        {
            FigurePicture picture = Show(Facing4.Front, "extra_sunglasses");
            Assert.IsTrue(Part(picture, WearLayer.Face).enabled);
            Assert.IsFalse(Part(picture, WearLayer.Crown).enabled);
            foreach (Image image in picture.Root.GetComponentsInChildren<Image>(true)) Assert.IsFalse(image.raycastTarget, image.name);

            picture.Show(art.Dress(Dressed("extra_sunglasses", "cap_gold")), Facing4.Back);

            Assert.IsFalse(Part(picture, WearLayer.Face).enabled, "sunglasses are out of sight from behind");
            Assert.AreEqual("cap_gold_back", Part(picture, WearLayer.Crown).sprite.name);
        }

        DressedArt Nico()
        {
            var prison = AssetDatabase.LoadAssetAtPath<PrisonArtSet>(FigureArtBuilder.PrisonSetPath);
            return prison.inmates[0].Dress(art.Dress(Look.Default), prison.mood);
        }

        // Everything that is drawn, in its order; a picture that is switched off is as good as none.
        static string[] Drawn(FigurePicture picture) => picture.Root.GetComponentsInChildren<Image>().Where(i => i.enabled)
            .Select(i => $"{i.name} {i.sprite.name} {i.rectTransform.anchoredPosition} {i.rectTransform.localEulerAngles} {i.rectTransform.localScale} {i.color}").ToArray();

        FigurePicture ShowNico()
        {
            var picture = new FigurePicture(holder.transform, "Figure", Anim);
            picture.Resize(Unit);
            picture.Show(Nico(), Facing4.Front);
            return picture;
        }

        [Test]
        public void WithoutAMood_NothingChanges()
        {
            FigurePicture picture = ShowNico();
            string[] before = Drawn(picture);
            string[] children = picture.Root.Cast<Transform>().Select(t => t.name).ToArray();

            picture.Feel(null);

            CollectionAssert.AreEqual(before, Drawn(picture));
            CollectionAssert.AreEqual(children, picture.Root.Cast<Transform>().Select(t => t.name));

            picture.Feel(MoodPlay.Rest(0));
            CollectionAssert.AreNotEqual(before, Drawn(picture));
            picture.Feel(null);
            CollectionAssert.AreEqual(before, Drawn(picture), "calm again");
        }

        [Test]
        public void AMood_HidesTheStraightArms_AndCalmBringsThemBack()
        {
            var straight = new object[] { FigurePart.NearArm, FigurePart.FarArm, WearLayer.NearHand, WearLayer.FarHand };
            FigurePicture picture = ShowNico();

            picture.Feel(MoodPlay.Rest(0));

            foreach (object part in straight) Assert.IsFalse(Part(picture, part).enabled, part + " with crossed arms");
            Assert.AreEqual("inmate_nico_bare", Part(picture, FigurePart.Head).sprite.name);
            Transform mood = picture.Root.Find("Mood");
            Assert.IsNotNull(mood);
            Assert.AreEqual(picture.Root.childCount - 1, mood.GetSiblingIndex(), "over everything he wears");
            CollectionAssert.AreEqual(Enum.GetNames(typeof(MoodPiece)), mood.Cast<Transform>().Select(t => t.name));
            foreach (Image image in mood.GetComponentsInChildren<Image>(true)) Assert.IsFalse(image.raycastTarget, image.name);

            picture.Feel(null);

            foreach (object part in straight) Assert.IsTrue(Part(picture, part).enabled, part + " when calm");
            Assert.AreEqual("inmate_nico_head", Part(picture, FigurePart.Head).sprite.name);
            Assert.IsFalse(mood.gameObject.activeSelf);
        }

        [Test]
        public void AFaceOnly_KeepsTheTurnedArms()
        {
            const float held = -40f;
            FigurePicture picture = ShowNico();
            picture.Show(Nico(), Facing4.Front, null, new FigurePicture.ArmTurns(0f, held));
            MoodPose face = MoodPlay.Rest(5);
            face.Arms = false;

            picture.Feel(face);

            Image arm = Part(picture, FigurePart.FarArm);
            Assert.IsTrue(arm.enabled, "he still holds something out");
            Assert.AreEqual(0f, Mathf.DeltaAngle(held, arm.rectTransform.localEulerAngles.z), Eps);
            Assert.IsFalse(Part(picture, MoodChild(MoodPiece.LeftUpper)).enabled);
            Assert.AreEqual("inmate_nico_bare", Part(picture, FigurePart.Head).sprite.name);
        }

        static string MoodChild(MoodPiece piece) => "Mood/" + piece;

        [Test]
        public void WithoutMoodArt_TheStraightArmsAimAtTheHands()
        {
            FigurePicture picture = Show(Facing4.Front, "outfit_guard");
            var pose = new MoodPose { LeftX = -30f, LeftY = 62f, RightX = 14.8f, RightY = 30.6f, Arms = true };

            picture.Feel(pose);

            Image arm = Part(picture, FigurePart.NearArm);
            Assert.IsTrue(arm.enabled);
            Vector2 hand = arm.rectTransform.anchoredPosition / Unit + (Vector2)(arm.rectTransform.localRotation * Vector2.down) * MoodRig.HandUnits;
            Assert.AreEqual(-1f, Mathf.Sign(hand.x));
            Assert.Greater(hand.y, arm.rectTransform.anchoredPosition.y / Unit, "raised");
            Assert.IsNull(picture.Root.Find("Mood"), "he has no face to change");
            Assert.AreEqual("skin_tone_1_headFront", Part(picture, FigurePart.Head).sprite.name);
        }

        [Test]
        public void Resize_ScalesWhatIsShown()
        {
            FigurePicture picture = Show(Facing4.Front);
            RectTransform head = Part(picture, FigurePart.Head).rectTransform;
            Vector2 at = head.anchoredPosition;
            Vector2 size = head.sizeDelta;

            picture.Resize(Unit / 2f);

            Assert.AreEqual(at.y / 2f, head.anchoredPosition.y, Eps);
            Assert.AreEqual(size.x / 2f, head.sizeDelta.x, Eps);
        }
    }
}
