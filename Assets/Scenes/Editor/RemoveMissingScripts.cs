using UnityEditor;
using UnityEngine;

// 반드시 이름이 Editor인 폴더 안에 둘 것 (예: Assets/Scenes/Editor)
public static class RemoveMissingScripts
{
    [MenuItem("Tools/선택한 오브젝트의 Missing Script 제거")]
    static void Run()
    {
        int count = 0;

        foreach (GameObject root in Selection.gameObjects)
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                count += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);

        Debug.Log($"Missing Script {count}개 제거");
    }
}
