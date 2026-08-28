using UnityEngine;
using System.Collections;

public class TrailEffect : MonoBehaviour
{
    public GameObject trailPrefab; // 잔상 프리팹
    public float spawnInterval = 0.1f; // 잔상 생성 간격
    public float trailLifetime = 1.0f; // 잔상의 수명

    private void Start()
    {
        StartCoroutine(SpawnTrail());
    }

    private IEnumerator SpawnTrail()
    {
        while (true)
        {
            GameObject trail = Instantiate(trailPrefab, transform.position, transform.rotation);
            Destroy(trail, trailLifetime); // trailLifetime 후에 trail 오브젝트 삭제
            yield return new WaitForSeconds(spawnInterval);
        }
    }
}