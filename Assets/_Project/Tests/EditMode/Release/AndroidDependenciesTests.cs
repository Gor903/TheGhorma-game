using System.IO;
using System.Linq;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Release
{
    // A bundle without a library still builds, so the gradle template is checked as text.
    public class AndroidDependenciesTests
    {
        static readonly string Line = string.Concat(AndroidDependencies.Required.Select(r => "    implementation '" + r + "'\n"));

        [Test]
        public void TheLibraryInTheTemplate_IsFound()
        {
            CollectionAssert.IsEmpty(AndroidDependencies.Missing("dependencies {\n" + Line + "**DEPS**}\n"));
        }

        [Test]
        public void TheCommittedTemplate_HasEveryLibrary()
        {
            CollectionAssert.IsEmpty(AndroidDependencies.Missing(File.ReadAllText(AndroidDependencies.MainTemplatePath)));
        }

        [TestCase(null)]
        [TestCase("dependencies {\n**DEPS**}\n")]
        [TestCase("dependencies {\n//    implementation 'com.google.android.gms:play-services-time:16.0.1'\n**DEPS**}\n")]
        [TestCase("dependencies {\n    implementation 'com.google.android.gms:play-services-time:15.0.0'\n**DEPS**}\n")]
        public void AMissingCommentedOutOrOtherVersion_IsNamed(string gradle)
        {
            CollectionAssert.AreEqual(AndroidDependencies.Required, AndroidDependencies.Missing(gradle));
        }
    }
}
