using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FollowCar : MonoBehaviour
{
    public Transform carTransform; // The car's transform to follow
    public Transform carPoint; // The specific point on the car to follow
    private Vector3 velocity = Vector3.zero; // For smooth damp

    // Update is called once per frame, after all objects have updated
    void LateUpdate()
    {
        if (carPoint != null)
        {
            // Smoothly move the camera towards the target position
            transform.position = Vector3.SmoothDamp(
                transform.position,
                carPoint.position,
                ref velocity,
                0.3f // Smoothness factor (adjust as needed)
            );
        }

        if (carTransform != null)
        {
            // Smoothly rotate the camera to look at the car
            Quaternion targetRotation = Quaternion.LookRotation(carTransform.position - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 5f * Time.deltaTime);
        }
    }
}
