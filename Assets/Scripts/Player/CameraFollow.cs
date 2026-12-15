using UnityEngine;

/// <summary>
/// Oyuncuyu üstten, eğik bir açıyla yumuşakça takip eden kamera.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [Tooltip("Hedefe göre kameranın konumu.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 16f, -10f);
    [Tooltip("Takip yumuşaklığı (saniye). Küçüldükçe kamera daha sıkı takip eder.")]
    [SerializeField] private float smoothTime = 0.15f;

    private Vector3 velocity;

    public void SetTarget(Transform t) => target = t;

    private void LateUpdate()
    {
        if (target == null) return;
        Vector3 desired = target.position + offset;
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
        transform.LookAt(target.position);
    }
}
