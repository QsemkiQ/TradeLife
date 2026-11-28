using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Book_Setings2 : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private bool isHovering = false;
    private bool isDragging = false;
    private Collider2D myCollider;
    private Camera cam;
    private MaterialPropertyBlock outlineBlock;
    
    void Awake()
    {
        myCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        cam = Camera.main;
    }

    void Update()
    {
        if (Mouse.current == null) return;

        Vector3 mouseScreen = Mouse.current.position.value;
        mouseScreen.z = Mathf.Abs(cam.transform.position.z - transform.position.z);
        Vector3 mouseWorld = cam.ScreenToWorldPoint(mouseScreen);
        mouseWorld.z = transform.position.z;

        bool hit = myCollider.OverlapPoint(mouseWorld);

        if (!isDragging)
        {
            if (hit && !isHovering)
            {
                isHovering = true;
                SetOutline(isHovering);
            }
            else if (!hit && isHovering)
            {
                isHovering = false;
                SetOutline(isHovering);
            }
        }
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (hit)
            {
                isDragging=true;
            }
        }
    }
    private void SetOutline(bool active)
    {
        if (outlineBlock == null) outlineBlock = new MaterialPropertyBlock();
        spriteRenderer.GetPropertyBlock(outlineBlock);
        outlineBlock.SetFloat("_OutlineEnabled", active ? 1f : 0f);
        spriteRenderer.SetPropertyBlock(outlineBlock);
    }
}
