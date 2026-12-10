using System.Collections;
using UnityEngine;

// 비활성화된 오브젝트는 코루틴을 못 돌리므로, 부활 대기를 대신 맡는 임시 오브젝트
public class RespawnTimer : MonoBehaviour
{
    public void Begin(GameObject target, Vector3 pos, Quaternion rot, float delay)
    {
        StartCoroutine(Run(target, pos, rot, delay));
    }

    IEnumerator Run(GameObject target, Vector3 pos, Quaternion rot, float delay)
    {
        yield return new WaitForSeconds(delay);

        target.transform.SetPositionAndRotation(pos, rot);
        target.SetActive(true);
        Debug.Log($"{target.name} 부활");
        Destroy(gameObject);
    }
}
