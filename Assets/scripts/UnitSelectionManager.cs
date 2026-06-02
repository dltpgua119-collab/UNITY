using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UnitSelectionManager : MonoBehaviour
{
    [Header("카메라 설정")]
    [SerializeField] private Camera mainCamera;

    [Header("선택 박스 시각 효과")]
    [SerializeField] private RectTransform selectionBoxUI;
    [SerializeField] private TextMeshProUGUI selectedCountText;

    [Header("이동 설정")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float formationSpacing = 1.5f;

    [Header("목적지 마커 색상 (Inspector에서 변경 가능)")]
    [SerializeField] private Color tankerMarkerColor = Color.red;
    [SerializeField] private Color dealerMarkerColor = Color.blue;
    [SerializeField] private Color healerMarkerColor = Color.green;
    [SerializeField] private Color kingMarkerColor = Color.yellow;
    [SerializeField] private Color allMarkerColor = Color.white;

    private Vector2 startMousePosition;
    private List<Selectable> selectedUnits = new List<Selectable>();
    private bool isDragging = false;

    private GameObject tankerMarker;
    private GameObject dealerMarker;
    private GameObject healerMarker;
    private GameObject kingMarker;
    private GameObject allMarker;

    private string currentSelectionType = "";

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (selectionBoxUI != null)
            selectionBoxUI.gameObject.SetActive(false);

        tankerMarker = CreateMarker(tankerMarkerColor);
        dealerMarker = CreateMarker(dealerMarkerColor);
        healerMarker = CreateMarker(healerMarkerColor);
        kingMarker = CreateMarker(kingMarkerColor);
        allMarker = CreateMarker(allMarkerColor);
    }

    GameObject CreateMarker(Color color)
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.transform.localScale = Vector3.one * 0.5f;
        Destroy(marker.GetComponent<Collider>());
        marker.GetComponent<Renderer>().material.color = color;
        marker.SetActive(false);
        return marker;
    }

    void Update()
    {
        HandleUnitSelection();
        HandleUnitMovement();
        HandleHotkeySelection();
    }

    #region 유닛 선택 로직

    void HandleUnitSelection()
    {
        if (Input.GetMouseButtonDown(0))
        {
            startMousePosition = Input.mousePosition;
            isDragging = true;
            DeselectAll();
        }

        if (Input.GetMouseButton(0) && isDragging)
        {
            UpdateSelectionBox();
        }

        if (Input.GetMouseButtonUp(0) && isDragging)
        {
            SelectUnitsInBox();
            isDragging = false;

            if (selectionBoxUI != null)
                selectionBoxUI.gameObject.SetActive(false);
        }
    }

    void UpdateSelectionBox()
    {
        if (selectionBoxUI == null) return;

        Vector2 currentMousePosition = Input.mousePosition;
        Vector2 boxCenter = (startMousePosition + currentMousePosition) / 2f;
        selectionBoxUI.position = boxCenter;

        Vector2 boxSize = new Vector2(
            Mathf.Abs(startMousePosition.x - currentMousePosition.x),
            Mathf.Abs(startMousePosition.y - currentMousePosition.y)
        );

        selectionBoxUI.sizeDelta = boxSize;
        selectionBoxUI.gameObject.SetActive(true);
    }

    void SelectUnitsInBox()
    {
        Vector2 min = Vector2.Min(startMousePosition, Input.mousePosition);
        Vector2 max = Vector2.Max(startMousePosition, Input.mousePosition);

        Selectable[] allSelectables = Object.FindObjectsByType<Selectable>(FindObjectsSortMode.None);

        foreach (Selectable selectable in allSelectables)
        {
            Vector3 screenPos = mainCamera.WorldToScreenPoint(selectable.transform.position);

            if (screenPos.x >= min.x && screenPos.x <= max.x &&
                screenPos.y >= min.y && screenPos.y <= max.y &&
                screenPos.z > 0)
            {
                selectable.IsSelected = true;
                if (!selectedUnits.Contains(selectable))
                    selectedUnits.Add(selectable);
            }
        }

        currentSelectionType = "drag";
        UpdateSelectedCountUI();
    }

    void DeselectAll()
    {
        foreach (Selectable selectable in selectedUnits)
        {
            if (selectable != null)
                selectable.IsSelected = false;
        }
        selectedUnits.Clear();
        UpdateSelectedCountUI();
    }

    #endregion

    #region 유닛 이동 로직

    void HandleUnitMovement()
    {
        if (Input.GetMouseButtonDown(1) && selectedUnits.Count > 0)
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, Mathf.Infinity, groundLayer))
            {
                Vector3 targetPosition = hit.point;
                MoveSelectedUnits(targetPosition);
                ShowMarkerForCurrentSelection(targetPosition);
            }
        }
    }

    void ShowMarkerForCurrentSelection(Vector3 position)
    {
        // 스페이스바(전체선택)일 때만 나머지 마커 숨기기
        if (currentSelectionType == "all")
        {
            tankerMarker.SetActive(false);
            dealerMarker.SetActive(false);
            healerMarker.SetActive(false);
            kingMarker.SetActive(false);
        }

        // 1,2,3,4키 우클릭 시 allMarker 숨기기
        if (currentSelectionType == "Tanker" || currentSelectionType == "Dealer" ||
            currentSelectionType == "Healer" || currentSelectionType == "Player")
        {
            allMarker.SetActive(false);
        }

        GameObject marker = null;

        switch (currentSelectionType)
        {
            case "Tanker": marker = tankerMarker; break;
            case "Dealer": marker = dealerMarker; break;
            case "Healer": marker = healerMarker; break;
            case "Player": marker = kingMarker; break;
            case "all":
            case "drag":
            default: marker = allMarker; break;
        }

        if (marker != null)
        {
            marker.transform.position = position + Vector3.up * 0.1f;
            marker.SetActive(true);
        }
    }

    void MoveSelectedUnits(Vector3 targetPosition)
    {
        if (selectedUnits.Count == 0) return;

        if (selectedUnits.Count == 1)
        {
            UnitMovement movement = selectedUnits[0].GetComponent<UnitMovement>();
            if (movement != null)
                movement.MoveToPosition(targetPosition, Vector3.zero);
            return;
        }

        int unitCount = selectedUnits.Count;
        float angleStep = 360f / unitCount;

        for (int i = 0; i < unitCount; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(
                Mathf.Cos(angle) * formationSpacing,
                0f,
                Mathf.Sin(angle) * formationSpacing
            );

            UnitMovement movement = selectedUnits[i].GetComponent<UnitMovement>();
            if (movement != null)
                movement.MoveToPosition(targetPosition, offset);
        }
    }

    #endregion

    #region 단축키 선택

    void HandleHotkeySelection()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            SelectAllUnits();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            SelectUnitsByName("Tanker");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            SelectUnitsByName("Dealer");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            SelectUnitsByName("Healer");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            SelectUnitsByName("Player");
        }
    }

    void SelectAllUnits()
    {
        DeselectAll();
        Selectable[] allUnits = Object.FindObjectsByType<Selectable>(FindObjectsSortMode.None);
        foreach (Selectable unit in allUnits)
        {
            unit.IsSelected = true;
            selectedUnits.Add(unit);
        }
        currentSelectionType = "all";
        UpdateSelectedCountUI();
        Debug.Log($"전체 {selectedUnits.Count}개 선택됨");
    }

    void SelectUnitsByName(string unitName)
    {
        DeselectAll();
        Selectable[] allUnits = Object.FindObjectsByType<Selectable>(FindObjectsSortMode.None);

        foreach (Selectable unit in allUnits)
        {
            if (unit.gameObject.name.Contains(unitName))
            {
                unit.IsSelected = true;
                selectedUnits.Add(unit);
            }
        }

        currentSelectionType = unitName;
        UpdateSelectedCountUI();
        Debug.Log($"{unitName} {selectedUnits.Count}개 선택됨");
    }

    void UpdateSelectedCountUI()
    {
        if (selectedCountText != null)
            selectedCountText.text = $"Selected: {selectedUnits.Count}";
    }

    #endregion
}