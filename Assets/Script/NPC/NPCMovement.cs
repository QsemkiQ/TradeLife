using UnityEngine;
using System;

public class NPCMovement : MonoBehaviour
{
    public float moveSpeed = 3f;

    private Vector3 targetPosition;
    private Action onReachTarget;
    private bool isMoving = false;
    private Vector3 baseScale = Vector3.one;

    public Vector3 TargetPosition => targetPosition;
    public bool IsMoving => isMoving;

    private void Awake()
    {
        // Запоминаем масштаб префаба (например, 0.3), чтобы не затирать его при повороте.
        baseScale = transform.localScale;
    }

    // Идти к точке
    public void MoveTo(Vector3 target, Action onComplete = null)
    {
        targetPosition = target;
        onReachTarget = onComplete;
        isMoving = true;
    }

    // Уйти со сцены (вправо) и удалиться
    public void LeaveScene(float distance = 15f)
    {
        // Идем вправо на distance
        Vector3 exitPosition = transform.position + Vector3.right * distance;

        // Когда дойдем — удаляем объект
        MoveTo(exitPosition, () => Destroy(gameObject));
    }

    private void Update()
    {
        if (!isMoving) return;

        // Поворот спрайта в сторону движения, сохраняя исходный масштаб.
        float scaleX = Mathf.Approximately(baseScale.x, 0f) ? 1f : Mathf.Abs(baseScale.x);

        if (targetPosition.x > transform.position.x + 0.1f)
            transform.localScale = new Vector3(scaleX, baseScale.y, baseScale.z);
        else if (targetPosition.x < transform.position.x - 0.1f)
            transform.localScale = new Vector3(-scaleX, baseScale.y, baseScale.z);

        // Движение к цели
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);

        // Проверка, дошел ли
        if (Vector3.Distance(transform.position, targetPosition) < 0.1f)
        {
            isMoving = false;
            onReachTarget?.Invoke();
        }
    }
}
