using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CustomCursor : MonoBehaviour
{
    [Header("Cursor Settings")]
    [SerializeField] private Texture2D cursorTexture;
    [SerializeField] private Vector2 cursorHotspot = new Vector2(0, 0);
    [SerializeField] private CursorMode cursorMode = CursorMode.Auto;

    void Start()
    {
        SetCustomCursor();
    }

    private void SetCustomCursor()
    {
        if (cursorTexture != null)
        {
            Cursor.SetCursor(cursorTexture, cursorHotspot, cursorMode);
        }
    }

    void OnDisable()
    {
        ResetCursor();
    }

    void OnDestroy()
    {
        ResetCursor();
    }

    private void ResetCursor()
    {
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }
}
