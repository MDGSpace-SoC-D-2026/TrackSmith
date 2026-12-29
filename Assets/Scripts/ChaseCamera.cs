using UnityEngine;

public class ChaseCamera : MonoBehaviour
{
  public Transform target;
  public Vector3 offset = new Vector3(0f, 4.5f, -9f);
  public float positionSmoothTime = 0.12f;
  public float lookAtHeight = 1.2f;
  public float rotationLerpSpeed = 8f;

  private Vector3 currentVelocity;

  private void LateUpdate()
  {
    if (target == null)
    {
      return;
    }

    Quaternion yawOnly = Quaternion.Euler(0f, target.eulerAngles.y, 0f);
    Vector3 desiredPosition = target.position + yawOnly * offset;

    transform.position = Vector3.SmoothDamp(
        transform.position,
        desiredPosition,
        ref currentVelocity,
        positionSmoothTime
    );

    Vector3 lookTarget = target.position + Vector3.up * lookAtHeight;
    Quaternion desiredRotation = Quaternion.LookRotation(lookTarget - transform.position);
    transform.rotation = Quaternion.Slerp(
        transform.rotation,
        desiredRotation,
        rotationLerpSpeed * Time.deltaTime
    );
  }
}
