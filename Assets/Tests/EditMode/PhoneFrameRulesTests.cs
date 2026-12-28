using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Wide screens get a phone-shaped frame in the middle; phones are left alone.</summary>
    public class PhoneFrameRulesTests
    {
        [TestCase(1206, 2622)]      // iPhone 17 Pro
        [TestCase(1080, 2340)]      // most Android phones
        [TestCase(1080, 1920)]      // the widest phones, 9:16
        [TestCase(750, 1334)]       // iPhone SE
        [TestCase(450, 840)]        // the frame on itch.io
        [TestCase(0, 0)]            // before there is a screen
        public void OrdinaryPhonesKeepTheWholeScreen(int width, int height)
        {
            Assert.IsFalse(PhoneFrameRules.Needed(width, height));
            Assert.AreEqual(width, PhoneFrameRules.Width(width, height));
            Assert.AreEqual(0, PhoneFrameRules.Left(width, height));
        }

        [TestCase(1398, 2034)]      // iPhone Duo, closed
        [TestCase(1878, 2670)]      // open
        [TestCase(2670, 1878)]      // open, on its side
        [TestCase(1640, 2360)]      // iPad
        [TestCase(1919, 1080)]      // a browser window
        public void WideScreensGetAPhoneInTheMiddle(int width, int height)
        {
            Assert.IsTrue(PhoneFrameRules.Needed(width, height));
            int frame = PhoneFrameRules.Width(width, height), left = PhoneFrameRules.Left(width, height);
            Assert.AreEqual(9f / 16f, frame / (float)height, 0.002f);
            Assert.Less(frame, width);
            Assert.AreEqual(width, left + frame + left);
        }

        [Test]
        public void CanvasesScaleAsUnityScalesThem()
        {
            Assert.AreEqual(0.5f, PhoneFrameRules.Scale(400f, 900f, 800f, 600f, 0f), 1e-4f);
            Assert.AreEqual(1.5f, PhoneFrameRules.Scale(400f, 900f, 800f, 600f, 1f), 1e-4f);
            Assert.AreEqual(System.Math.Sqrt(0.75), PhoneFrameRules.Scale(400f, 900f, 800f, 600f, 0.5f), 1e-4f);
        }
    }
}
