using CoreInspectorSamples;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CoreInspector.DemoTests
{
    public sealed class DemoAssetsTests
    {
        [Test]
        public void SkillLibraryLoadsOdinData()
        {
            var library = AssetDatabase.LoadAssetAtPath<SkillLibrary>("Assets/Demo/SkillLibrary.asset");
            Assert.IsNotNull(library);
            Assert.IsNotNull(library.area);
            Assert.IsNotNull(library.waves);
        }

        [Test]
        public void LayoutSceneHasDemoComponent()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Demo/Scenes/CoreInspectorDemo.unity");
            try
            {
                Assert.IsTrue(System.Array.Exists(scene.GetRootGameObjects(),
                    root => root.GetComponent<global::Test>() != null));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
