# 🎯 HƯỚNG DẪN SỬ DỤNG SLOT PREFAB VỚI GRID SYSTEM

## 📋 **TỔNG QUAN**

RopeGridSystem giờ đã được nâng cấp để hỗ trợ **spawn slot prefabs** tại mỗi grid cell. Điều này cho phép:
- ✅ Visualize grid cells bằng slot prefabs
- ✅ Pegs có thể snap vào slots
- ✅ Hiển thị available positions cho players
- ✅ Tạo gameplay giống Tangle Master 3D

---

## 🏗️ **CẤU TRÚC GRID + SLOTS**

```
RopeGridSystem GameObject
├─ [Rope Grid System (Script)]
│  ├─ Slot Prefab: RopeTangledPegSlot prefab
│  ├─ Auto Spawn Slots: ✅ true
│  └─ Slots Parent: (optional parent transform)
└─ Slots (auto-spawned)
   ├─ Slot_(0,0)
   ├─ Slot_(0,1)
   ├─ Slot_(1,0)
   └─ ... (total = gridWidth × gridHeight)
```

---

## ⚙️ **SETUP TRONG INSPECTOR**

### **RopeGridSystem Component:**

```yaml
Grid Configuration:
  Grid Width: 6
  Grid Height: 6
  Cell Size: 1.0
  Grid Origin: (-2.5, 0, -2.5)

Slot Prefab:
  Slot Prefab: [Drag RopeTangledPegSlot prefab]
  Auto Spawn Slots: ✅ true
  Slots Parent: [Optional - parent transform để organize]

Visual:
  Show Grid: ✅ true
  Grid Color: (0.5, 0.5, 0.5, 0.3)
```

---

## 🎨 **TẠO SLOT PREFAB**

### **Bước 1: Tạo Slot GameObject**

```
1. Hierarchy → Create → 3D Object → Cylinder (hoặc Cube)
2. Rename: "RopeTangledPegSlot"
3. Scale: (0.8, 0.1, 0.8) - flat disc shape
4. Position: (0, 0, 0)
```

### **Bước 2: Add Material**

```
1. Create → Material → "SlotMaterial"
2. Color: Semi-transparent (R:1, G:1, B:1, A:0.3)
3. Rendering Mode: Transparent
4. Drag material vào Slot GameObject
```

### **Bước 3: Add RopeTangledPegSlot Script**

```
1. Select Slot GameObject
2. Add Component → "Rope Tangled Peg Slot"
3. Configure:
   - Current Peg: (null - assigned runtime)
   - Tint Color: Yellow (1, 1, 0, 0.5)
```

### **Bước 4: Save as Prefab**

```
1. Drag Slot GameObject từ Hierarchy vào folder Assets/Prefabs
2. Prefab created: "RopeTangledPegSlot.prefab"
3. Delete Slot từ Hierarchy (sẽ spawn lại bằng Grid System)
```

---

## 🎮 **SỬ DỤNG**

### **Cách 1: Auto Spawn (Recommended)**

```
1. Select RopeGridSystem GameObject
2. Assign Slot Prefab
3. Check "Auto Spawn Slots" = ✅ true
4. Press Play
→ Slots tự động spawn tại tất cả cells
```

### **Cách 2: Manual Spawn**

```csharp
// Trong code
RopeGridSystem gridSystem = FindObjectOfType<RopeGridSystem>();

// Spawn tất cả slots
gridSystem.SpawnAllSlots();

// Hoặc spawn slot tại vị trí cụ thể
GameObject slot = gridSystem.SpawnSlotAt(2, 3); // Grid (2, 3)
```

### **Cách 3: Selective Spawn**

```csharp
// Chỉ spawn slots tại những vị trí cụ thể
for (int x = 0; x < 6; x++)
{
    for (int y = 0; y < 6; y++)
    {
        // Chỉ spawn slots ở biên
        if (x == 0 || x == 5 || y == 0 || y == 5)
        {
            gridSystem.SpawnSlotAt(x, y);
        }
    }
}
```

---

## 🔧 **API METHODS**

### **SpawnAllSlots()**
```csharp
// Spawn slot prefab tại TẤT CẢ grid cells
gridSystem.SpawnAllSlots();
```

### **SpawnSlotAt(int x, int y)**
```csharp
// Spawn slot tại vị trí cụ thể
GameObject slot = gridSystem.SpawnSlotAt(2, 3);
```

### **ClearAllSlots()**
```csharp
// Xóa tất cả spawned slots
gridSystem.ClearAllSlots();
```

### **GetSlotAt(int x, int y)**
```csharp
// Lấy slot GameObject tại vị trí cụ thể
GameObject slot = gridSystem.GetSlotAt(2, 3);
if (slot != null)
{
    var slotComponent = slot.GetComponent<RopeTangledPegSlot>();
    // ...
}
```

---

## 🎯 **USE CASES**

### **Use Case 1: Fixed Grid Layout**

```
Setup:
- 6x6 grid
- Auto Spawn Slots = ✅ true
- All 36 slots visible

Result:
- Players thấy toàn bộ grid
- Có thể đặt pegs vào bất kỳ slot nào
- Visual feedback rõ ràng
```

### **Use Case 2: Level-Specific Slots**

```csharp
// Level có pattern cụ thể
void SpawnLevelSlots(int levelIndex)
{
    gridSystem.ClearAllSlots();
    
    if (levelIndex == 1)
    {
        // Level 1: Chỉ có 3 slots (triangle pattern)
        gridSystem.SpawnSlotAt(2, 1);
        gridSystem.SpawnSlotAt(1, 4);
        gridSystem.SpawnSlotAt(3, 4);
    }
    else if (levelIndex == 2)
    {
        // Level 2: Line pattern
        for (int x = 0; x < 6; x++)
        {
            gridSystem.SpawnSlotAt(x, 3);
        }
    }
}
```

### **Use Case 3: Dynamic Slot Enable/Disable**

```csharp
// Disable slots đang bị occupied
void UpdateSlotVisibility()
{
    for (int x = 0; x < 6; x++)
    {
        for (int y = 0; y < 6; y++)
        {
            GameObject slot = gridSystem.GetSlotAt(x, y);
            if (slot != null)
            {
                bool isOccupied = gridSystem.IsCellOccupied(x, y);
                slot.SetActive(!isOccupied); // Ẩn slot nếu đã có peg
            }
        }
    }
}
```

---

## 🎨 **VISUAL VARIATIONS**

### **Slot Colors theo State:**

```csharp
// Tint slot based on state
var slotComponent = slot.GetComponent<RopeTangledPegSlot>();

// Available slot
slotComponent.ResetColor(); // Normal color

// Hover slot (mouse over)
slotComponent.tintColor = Color.yellow;
slotComponent.Tint();

// Selected slot (peg placed)
slotComponent.tintColor = Color.green;
slotComponent.Tint();

// Invalid slot (blocked)
slotComponent.tintColor = Color.red;
slotComponent.Tint();
```

---

## 🚀 **PERFORMANCE TIPS**

### **1. Object Pooling cho Slots**

```csharp
// Thay vì Instantiate/Destroy, dùng pool
List<GameObject> slotPool = new List<GameObject>();

GameObject GetSlotFromPool()
{
    foreach (var slot in slotPool)
    {
        if (!slot.activeInHierarchy)
        {
            slot.SetActive(true);
            return slot;
        }
    }
    
    // Create new if pool empty
    GameObject newSlot = Instantiate(slotPrefab);
    slotPool.Add(newSlot);
    return newSlot;
}
```

### **2. LOD cho Slots**

```csharp
// Giảm chi tiết khi camera xa
void UpdateSlotLOD(float cameraDistance)
{
    foreach (var slot in spawnedSlots)
    {
        var meshFilter = slot.GetComponent<MeshFilter>();
        if (cameraDistance > 20f)
        {
            // Use low-poly mesh
            meshFilter.mesh = simpleMesh;
        }
        else
        {
            // Use high-poly mesh
            meshFilter.mesh = detailedMesh;
        }
    }
}
```

### **3. Batch Rendering**

```
- Dùng cùng 1 material cho tất cả slots
- Enable GPU Instancing trong material
- Tắt Cast Shadows nếu không cần
```

---

## 🎯 **INTEGRATION VỚI PEG SYSTEM**

### **Snap Peg to Nearest Slot:**

```csharp
void SnapPegToSlot(RopeTangledPeg peg)
{
    // Get current position
    Vector3 pegPos = peg.transform.position;
    
    // Find nearest slot
    Vector2Int gridPos = gridSystem.WorldToGrid(pegPos);
    GameObject nearestSlot = gridSystem.GetSlotAt(gridPos.x, gridPos.y);
    
    if (nearestSlot != null)
    {
        // Snap peg to slot position
        Vector3 slotPos = gridSystem.GridToWorld(gridPos.x, gridPos.y);
        peg.transform.position = slotPos;
        
        // Update slot reference
        var slotComponent = nearestSlot.GetComponent<RopeTangledPegSlot>();
        slotComponent.currentPeg = peg;
        
        // Occupy cell
        gridSystem.OccupyCell(gridPos.x, gridPos.y, peg.gameObject);
    }
}
```

---

## ✅ **FINAL CHECKLIST**

```
☐ Slot prefab created với visual (Cylinder/Cube)
☐ Material transparent assigned
☐ RopeTangledPegSlot script attached
☐ Prefab saved trong Assets/Prefabs
☐ RopeGridSystem có Slot Prefab assigned
☐ Auto Spawn Slots = ✅ true
☐ Press Play → Slots spawn correctly
☐ Check Console: "[GridSystem] Spawned X slot prefabs"
☐ Scene view hiện slots tại tất cả cells
☐ Test snap peg vào slot
```

---

## 🎉 **EXAMPLE SETUP**

```
Scene Hierarchy (After Press Play):
├─ RopeGridSystem
│  └─ Slots (spawned)
│     ├─ Slot_(0,0)
│     ├─ Slot_(0,1)
│     ├─ Slot_(0,2)
│     ├─ ...
│     └─ Slot_(5,5)
├─ RopePhysicsSolver
├─ RopeGroups
│  └─ RopeGroup instances
└─ Main Camera

Console Log:
[GridSystem] Initialized 6x6 grid with 36 cells
[GridSystem] Spawned 36 slot prefabs
```

---

## 🔍 **DEBUGGING**

### **Problem: Slots không spawn**
```
✅ Check:
- slotPrefab != null
- autoSpawnSlots == true
- Console có error không
- Slot prefab có RopeTangledPegSlot script
```

### **Problem: Slots spawn sai vị trí**
```
✅ Check:
- Grid Origin đúng không
- Cell Size phù hợp
- Slot prefab position = (0, 0, 0) ban đầu
```

### **Problem: Performance lag**
```
✅ Fix:
- Giảm grid size (6x6 thay vì 10x10)
- Use object pooling
- Disable shadows cho slots
- Batch rendering với GPU instancing
```

---

**🎉 System hoàn chỉnh! Giờ bạn có grid system với visual slots để pegs snap vào!** 🚀

