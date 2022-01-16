using UnityEngine;

public class Painter : MonoBehaviour
{
    private Camera _mainCamera;

    [SerializeField] private Material shaderMat;
    [SerializeField] private int brushSize = 15;

    private Texture2D _maskTexture;
    private Vector3 _scale;
    private static readonly int Mask = Shader.PropertyToID("_Mask");

    private void Awake()
    {
        _mainCamera = FindObjectOfType<Camera>();
        _maskTexture = (Texture2D)shaderMat.GetTexture(Mask);
        _scale = transform.localScale;
    }

    private void Start()
    {
        ResetMask();
    }

    private void Update()
    {
        if (Input.GetMouseButton(0))
        {
            var ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
            Physics.Raycast(ray, out RaycastHit hit);

            if (hit.collider && hit.collider.name == name)
            {
                CutRectangleHole(hit.textureCoord);
            }
        }

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            if (
                (touch.phase == TouchPhase.Began || touch.phase == TouchPhase.Moved) &&
                touch.phase != TouchPhase.Canceled &&
                touch.phase != TouchPhase.Ended
            )
            {
                var ray = _mainCamera.ScreenPointToRay(touch.position);
                Physics.Raycast(ray, out RaycastHit hit);

                if (hit.collider && hit.collider.name == name)
                {
                    CutRectangleHole(hit.textureCoord);
                }
            }
        }
    }

    private void CutRectangleHole(Vector2 pixelUV)
    {
        #region Calculate hole sizes

        int maskWidth = _maskTexture.width - 1;
        int maskHeight = _maskTexture.height - 1;

        pixelUV.x *= _maskTexture.width;
        pixelUV.y *= _maskTexture.height;
        
        var brushSizeX = brushSize * (1 + 1 - _scale.x);
        var brushSizeY = brushSize * (1 + 1 - _scale.y);

        // Get Brush quad size
        Vector2Int bottomLeft = new Vector2Int((int)(pixelUV.x - brushSizeX / 2), (int)(pixelUV.y - brushSizeY / 2));
        Vector2Int topRight = new Vector2Int((int)(pixelUV.x + brushSizeX / 2), (int)(pixelUV.y + brushSizeY / 2));

        var ellipseRadiusX = (topRight.x - bottomLeft.x) / 2f;
        var ellipseRadiusY = (topRight.y - bottomLeft.y) / 2f;

        bottomLeft.x = bottomLeft.x >= 0 ? bottomLeft.x : 0;
        bottomLeft.y = bottomLeft.y >= 0 ? bottomLeft.y : 0;

        topRight.x = topRight.x < maskWidth ? topRight.x : maskWidth;
        topRight.y = topRight.y < maskHeight ? topRight.y : maskHeight;

        #endregion

        var size = topRight - bottomLeft;

        for (var i = size.x; i > 0; i--)
        {
            for (var j = size.y; j > 0; j--)
            {
                var xPos = bottomLeft.x + i;
                var yPos = bottomLeft.y + j;
                var horizontal = (xPos - pixelUV.x) / ellipseRadiusX;
                var vertical = (yPos - pixelUV.y) / ellipseRadiusY;

                //Check if pixel in ellipse
                if (
                    xPos < maskWidth &&
                    yPos < maskHeight &&
                    horizontal * horizontal + vertical * vertical <= 1
                )
                {
                    _maskTexture.SetPixel(xPos, yPos, Color.black);
                }
            }
        }

        _maskTexture.Apply();
    }

    private void ResetMask()
    {
        var pixels = _maskTexture.GetPixels(0, 0, _maskTexture.width, _maskTexture.height, 0);

        for (var i = pixels.Length - 1; i >= 0; i--)
        {
            pixels[i] = Color.white;
        }

        _maskTexture.SetPixels(0, 0, _maskTexture.width, _maskTexture.height, pixels, 0);
        _maskTexture.Apply();
    }

    private void OnApplicationQuit()
    {
        ResetMask();
    }
}