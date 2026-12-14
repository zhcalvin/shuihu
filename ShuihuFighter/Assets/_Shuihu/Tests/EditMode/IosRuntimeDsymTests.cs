using System.Linq;
using NUnit.Framework;
using Shuihu.EditorTools;
using UnityEditor.iOS.Xcode;

namespace Shuihu.Core.Tests
{
    /// <summary>
    /// Xcode embeds Unity's static UnityRuntime.framework as a stub dylib with no dSYM, and App Store Connect
    /// then reports "The archive did not include a dSYM for the UnityRuntime.framework". The exported
    /// project gets one build phase, after Embed Frameworks, that makes that dSYM.
    /// </summary>
    public class IosRuntimeDsymTests
    {
        private const string MinimalProject = @"// !$*UTF8*$!
{
	archiveVersion = 1;
	classes = {
	};
	objectVersion = 56;
	objects = {
		AA0000000000000000000001 /* Project object */ = {
			isa = PBXProject;
			buildConfigurationList = AA0000000000000000000004;
			compatibilityVersion = ""Xcode 14.0"";
			mainGroup = AA0000000000000000000002;
			projectDirPath = """";
			projectRoot = """";
			targets = (
				AA0000000000000000000003 /* Unity-iPhone */,
			);
		};
		AA0000000000000000000002 = {
			isa = PBXGroup;
			children = (
			);
			sourceTree = ""<group>"";
		};
		AA0000000000000000000003 /* Unity-iPhone */ = {
			isa = PBXNativeTarget;
			buildConfigurationList = AA0000000000000000000005;
			buildPhases = (
			);
			buildRules = (
			);
			dependencies = (
			);
			name = ""Unity-iPhone"";
			productName = ""Unity-iPhone"";
			productType = ""com.apple.product-type.application"";
		};
		AA0000000000000000000004 = {
			isa = XCConfigurationList;
			buildConfigurations = (
				AA0000000000000000000006,
			);
			defaultConfigurationName = Release;
		};
		AA0000000000000000000005 = {
			isa = XCConfigurationList;
			buildConfigurations = (
				AA0000000000000000000007,
			);
			defaultConfigurationName = Release;
		};
		AA0000000000000000000006 = {
			isa = XCBuildConfiguration;
			buildSettings = {
			};
			name = Release;
		};
		AA0000000000000000000007 = {
			isa = XCBuildConfiguration;
			buildSettings = {
			};
			name = Release;
		};
	};
	rootObject = AA0000000000000000000001;
}
";

        private static PBXProject NewProject()
        {
            var project = new PBXProject();
            project.ReadFromString(MinimalProject);
            return project;
        }

        private static string[] PhaseNames(PBXProject project) =>
            project.GetAllBuildPhasesForTarget(project.GetUnityMainTargetGuid())
                .Select(project.GetBuildPhaseName).ToArray();

        [Test]
        public void AddsTheDsymPhaseLast_SoItRunsAfterEmbedFrameworks()
        {
            var project = NewProject();
            string target = project.GetUnityMainTargetGuid();
            project.AddCopyFilesBuildPhase(target, "Embed Frameworks", "", "10");

            Assert.That(IosStoreSettings.AddRuntimeDsym(project), Is.True);

            Assert.That(PhaseNames(project), Is.EqualTo(new[] { "Embed Frameworks", IosStoreSettings.RuntimeDsymPhase }));
        }

        [Test]
        public void AddsThePhaseOnlyOnce()
        {
            var project = NewProject();
            IosStoreSettings.AddRuntimeDsym(project);

            Assert.That(IosStoreSettings.AddRuntimeDsym(project), Is.False);
            Assert.That(PhaseNames(project).Count(n => n == IosStoreSettings.RuntimeDsymPhase), Is.EqualTo(1));
        }

        [Test]
        public void Script_WritesTheEmbeddedStubsDsymWhereTheArchiveCollectsDsyms()
        {
            string script = IosStoreSettings.RuntimeDsymScript;
            StringAssert.Contains("dsymutil", script);
            StringAssert.Contains("${TARGET_BUILD_DIR}/${FRAMEWORKS_FOLDER_PATH}/UnityRuntime.framework/UnityRuntime", script);
            StringAssert.Contains("${DWARF_DSYM_FOLDER_PATH}/UnityRuntime.framework.dSYM", script);
            StringAssert.Contains("dwarf-with-dsym", script);
        }
    }
}
