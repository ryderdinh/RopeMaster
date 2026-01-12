﻿using UnityEngine;
using UnityEngine.EventSystems;
using System;

/// <summary>
/// ✅ ROPE INPUT MANAGER - Quản lý input tối ưu cho mobile
/// Hỗ trợ cả touch và mouse, tránh GC alloc
/// </summary>
public class RopeInputManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private LayerMask pegLayerMask = -1;
    [SerializeField] private LayerMask floorLayerMask = -1;
    
    [Header("Touch Settings")]
    [SerializeField] private float tapThreshold = 0.2f;
    [SerializeField] private float dragThreshold = 10f;
    [SerializeField] private float pegHoverHeight = 1f;
    
    [Header("Drag Mode")]
    [Tooltip("Nếu true: peg snap vào grid. Nếu false: peg di chuyển tự do")]
    [SerializeField] private bool snapToGrid = true;
    [SerializeField] private float smoothDragSpeed = 15f;
    
    [Header("Raycast Settings")]
    [SerializeField] private float maxRaycastDistance = 100f;
    
    // Events
    public event Action<RopeTangledPeg> OnPegSelected;
    public event Action<Vector3> OnPegDragged;
    public event Action<RopeTangledPeg, RopeTangledPegSlot> OnPegDropped;
    public event Action OnCancelled;
    
    // State
    private RopeTangledPeg _selectedPeg;
    private Vector3 _touchStartPos;
    private float _touchStartTime;
    private bool _isDragging;
    private Plane _floorPlane;
    
    // Cache để tránh GC alloc
    private Ray _cachedRay;
    private RaycastHit _cachedHit;
    private Vector3 _cachedWorldPos;
    
    // Properties
    public RopeTangledPeg SelectedPeg => _selectedPeg;
    public bool IsDragging => _isDragging;
    
    private void Awake()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
        
        _floorPlane = new Plane(Vector3.up, Vector3.zero);
    }
    
    private void Update()
    {
        // ✅ MOBILE TOUCH INPUT
        if (Input.touchCount > 0)
        {
            HandleTouch(Input.GetTouch(0));
        }
        // ✅ MOUSE INPUT (for testing)
        else
        {
            HandleMouse();
        }
    }
    
    /// <summary>
    /// ✅ XỬ LÝ TOUCH INPUT (tối ưu mobile)
    /// </summary>
    private void HandleTouch(Touch touch)
    {
        switch (touch.phase)
        {
            case TouchPhase.Began:
                OnTouchBegan(touch.position);
                break;
                
            case TouchPhase.Moved:
            case TouchPhase.Stationary:
                OnTouchMoved(touch.position);
                break;
                
            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                OnTouchEnded(touch.position);
                break;
        }
    }
    
    /// <summary>
    /// ✅ XỬ LÝ MOUSE INPUT (for editor testing)
    /// </summary>
    private void HandleMouse()
    {
        if (Input.GetMouseButtonDown(0))
        {
            OnTouchBegan(Input.mousePosition);
        }
        else if (Input.GetMouseButton(0))
        {
            OnTouchMoved(Input.mousePosition);
        }
        else if (Input.GetMouseButtonUp(0))
        {
            OnTouchEnded(Input.mousePosition);
        }
    }
    
    /// <summary>
    /// ✅ BẮT ĐẦU TOUCH
    /// </summary>
    private void OnTouchBegan(Vector2 screenPos)
    {
        // Check if touching UI
        if (IsPointerOverUI(screenPos))
        {
            return;
        }
        
        _touchStartPos = screenPos;
        _touchStartTime = Time.time;
        _isDragging = false;
        
        // ✅ RAYCAST TO PEG
        RopeTangledPeg peg = RaycastToPeg(screenPos);
        if (peg != null && peg.pegType != PegType.Fixed)
        {
            _selectedPeg = peg;
            OnPegSelected?.Invoke(peg);
        }
    }
    
    /// <summary>
    /// ✅ DI CHUYỂN TOUCH
    /// </summary>
    private void OnTouchMoved(Vector2 screenPos)
    {
        if (_selectedPeg == null) return;
        
        // Check if drag threshold exceeded
        float dragDistance = Vector2.Distance(_touchStartPos, screenPos);
        if (!_isDragging && dragDistance > dragThreshold)
        {
            _isDragging = true;
        }
        
        if (_isDragging)
        {
            // ✅ GET WORLD POSITION FROM SCREEN
            Vector3 worldPos = GetWorldPositionFromScreen(screenPos);
            if (worldPos != Vector3.zero)
            {
                OnPegDragged?.Invoke(worldPos);
            }
        }
    }
    
    /// <summary>
    /// ✅ KẾT THÚC TOUCH
    /// </summary>
    private void OnTouchEnded(Vector2 _)
    {
        if (_selectedPeg == null) return;
        
        // ✅ FIND NEAREST SLOT
        RopeTangledPegSlot nearestSlot = FindNearestSlot(_selectedPeg);
        
        // ✅ NOTIFY DROP
        OnPegDropped?.Invoke(_selectedPeg, nearestSlot);
        
        // ✅ RESET STATE
        _selectedPeg = null;
        _isDragging = false;
    }
    
    /// <summary>
    /// ✅ RAYCAST TO PEG (no alloc)
    /// </summary>
    private RopeTangledPeg RaycastToPeg(Vector2 screenPos)
    {
        _cachedRay = mainCamera.ScreenPointToRay(screenPos);
        
        if (Physics.Raycast(_cachedRay, out _cachedHit, maxRaycastDistance, pegLayerMask))
        {
            return _cachedHit.collider.GetComponent<RopeTangledPeg>();
        }
        
        return null;
    }
    
    /// <summary>
    /// ✅ GET WORLD POSITION FROM SCREEN (no alloc)
    /// </summary>
    private Vector3 GetWorldPositionFromScreen(Vector2 screenPos)
    {
        _cachedRay = mainCamera.ScreenPointToRay(screenPos);
        
        // ✅ RAYCAST TO FLOOR PLANE
        if (_floorPlane.Raycast(_cachedRay, out float enter))
        {
            _cachedWorldPos = _cachedRay.GetPoint(enter);
            _cachedWorldPos.y = pegHoverHeight;
            return _cachedWorldPos;
        }
        
        // ✅ FALLBACK: RAYCAST TO FLOOR COLLIDER
        if (Physics.Raycast(_cachedRay, out _cachedHit, maxRaycastDistance, floorLayerMask))
        {
            _cachedWorldPos = _cachedHit.point;
            _cachedWorldPos.y = pegHoverHeight;
            return _cachedWorldPos;
        }
        
        return Vector3.zero;
    }
    
    /// <summary>
    /// ✅ FIND NEAREST SLOT
    /// </summary>
    private RopeTangledPegSlot FindNearestSlot(RopeTangledPeg peg)
    {
        RopeTangledPegSlot[] slots = FindObjectsOfType<RopeTangledPegSlot>();
        RopeTangledPegSlot nearest = null;
        float minDistance = float.MaxValue;
        float maxSnapDistance = 1.5f;
        
        Vector3 pegPos = peg.transform.position;
        
        foreach (var slot in slots)
        {
            // Skip occupied slots
            if (slot.currentPeg != null && slot.currentPeg != peg)
            {
                continue;
            }
            
            float distance = Vector3.Distance(pegPos, slot.transform.position);
            if (distance < minDistance && distance < maxSnapDistance)
            {
                minDistance = distance;
                nearest = slot;
            }
        }
        
        return nearest;
    }
    
    /// <summary>
    /// ✅ CHECK IF POINTER OVER UI (tránh chọn peg khi touch UI)
    /// </summary>
    private bool IsPointerOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        
        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = screenPos
        };
        
        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        
        return results.Count > 0;
    }
    
    /// <summary>
    /// ✅ CANCEL CURRENT DRAG
    /// </summary>
    public void CancelDrag()
    {
        if (_selectedPeg != null)
        {
            OnCancelled?.Invoke();
            _selectedPeg = null;
            _isDragging = false;
        }
    }
    
    /// <summary>
    /// ✅ SET FLOOR HEIGHT
    /// </summary>
    public void SetFloorHeight(float height)
    {
        _floorPlane = new Plane(Vector3.up, new Vector3(0, height, 0));
    }
}

