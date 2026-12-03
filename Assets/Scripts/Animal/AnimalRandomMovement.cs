using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimalRandomMovement : MonoBehaviour
{
    public float moveSpeed = 2f;
    public float moveRange = 1f;
    public float waitTime = 2f;

    private Vector3 startPosition;
    private Vector3 targetPosition;
    private bool isMoving = false;
    private Animator Animator;

    void Start()
    {
        Animator = GetComponent<Animator>();
        startPosition = transform.position;
        SetRandomTargetPosition();
    }

    void Update()
    {
        if (isMoving)
        {
            Animator.SetBool("IsMoving", true);
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetPosition) < 0.1f)
            {
                isMoving = false;
                Invoke(nameof(SetRandomTargetPosition), waitTime);
            }
            Vector3 direction = (targetPosition - transform.position).normalized;
            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * moveSpeed);
            }
        }
        else
        {
            Animator.SetBool("IsMoving", false);
        }
    }

    void SetRandomTargetPosition()
    {
        float randomX = Random.Range(-moveRange, moveRange);
        float randomZ = Random.Range(-moveRange, moveRange);

        targetPosition = new Vector3(startPosition.x + randomX, transform.position.y, startPosition.z + randomZ);

        isMoving = true;
    }
}
