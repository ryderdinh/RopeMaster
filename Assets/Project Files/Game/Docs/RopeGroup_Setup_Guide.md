# 🎯 HƯỚNG DẪN SETUP ROPE GROUP - HOÀN CHỈNH

## 📊 **TỔNG QUAN HỆ THỐNG MỚI**

### **Thay đổi chính:**
1. ✅ **Pegs luôn nằm trong RopeGroup prefab** - không spawn riêng
2. ✅ **Dynamic Rope Count** - tự động detect 1 hoặc 2 ropes
3. ✅ **Auto enable/disable** - Rope2 và Peg3 tự động bật/tắt theo rope count
4. ✅ **Topology:**
   - **1 Rope**: Peg1 ↔ Peg2 (Peg3 bị tắt)
   - **2 Ropes**: Peg1 ↔ Peg2 ↔ Peg3

---

## 🏗️ **BƯỚC 1: TẠO ROPE GROUP PREFAB**

### **1.1. Tạo Hierarchy Structure:**

```
RopeGroup (GameObject)
├─ Rope 1 (ObiRope)
│  ├─ ObiRopeCursor
│  ├─ ObiRopeExtrudedRenderer
│  └─ 2x ObiParticleAttachment
├─ Rope 2 (ObiRope)
│  ├─ ObiRopeCursor
│  ├─ ObiRopeExtrudedRenderer
│  └─ 2x ObiParticleAttachment
├─ Peg 1 (RopeTangledPeg)
│  ├─ Sphere Collider
│  ├─ ObiCollider
│  └─ Visual (CylinderNormal + Sphere)
├─ Peg 2 (RopeTangledPeg)
│  ├─ Sphere Collider
│  ├─ ObiCollider
│  └─ Visual (CylinderNormal + Sphere)
└─ Peg 3 (RopeTangledPeg)
   ├─ Sphere Collider
   ├─ ObiCollider
   └─ Visual (CylinderNormal + Sphere)
```

### **1.2. Add RopeGroupItem Component:**

Select `RopeGroup` GameObject → **Add Component** → `RopeGroupItem`

---

## ⚙️ **BƯỚC 2: CONFIGURE ROPE GROUP ITEM**

### **2.1. Configuration Section:**

```yaml
Configuration:
  Rope Count: 2
    # 1 = Chỉ dùng Rope1 (Peg1↔Peg2), tắt Rope2 và Peg3
    # 2 = Dùng cả Rope1 + Rope2 (Peg1↔Peg2↔Peg3)
    # AUTO-DETECT: Tự động detect từ active state của Rope1/Rope2
```

### **2.2. Ropes Section:**

```yaml
Ropes:
  Rope 1: Drag "Rope 1" GameObject vào đây
  Rope 2: Drag "Rope 2" GameObject vào đây
```

### **2.3. Rope Cursors Section:**

```yaml
Rope Cursors:
  Cursor 1: Drag ObiRopeCursor từ "Rope 1"
  Cursor 2: Drag ObiRopeCursor từ "Rope 2"
```

### **2.4. Pegs (Climbers) Section:**

```yaml
Pegs (Climbers):
  Peg 1: Drag "Peg 1" GameObject vào đây
  Peg 2: Drag "Peg 2" GameObject vào đây
  Peg 3: Drag "Peg 3" GameObject vào đây
```

### **2.5. Roll out/in Settings:**

```yaml
Roll out/in thresholds:
  Out Threshold: 0.5    # Khi rope căng vượt 0.5m thì extend
  In Threshold: 0.2     # Khi rope chùng < 0.2m thì retract

Roll out/in speeds:
  Out Speed: 8          # Tốc độ extend bình thường
  In Speed: 3           # Tốc độ retract bình thường
```

### **2.6. Drag Behavior:**

```yaml
Drag Behavior:
  Drag Out Speed Multiplier: 2    # Extend nhanh gấp 2 khi drag
  Disable Retract While Dragging: ✅ true
  Retract Delay: 0.3              # Delay 0.3s sau khi drop
  Post Drop Retract Speed: 5      # Retract nhanh sau drop
```

### **2.7. Tension Limit:**

```yaml
Tension Limit:
  Max Tension Allowed: 2          # Rope căng tối đa 2m
  Block On Max Tension: ✅ true   # Block kéo xa hơn
```

---

## 🔧 **BƯỚC 3: SETUP ROPE 1**

### **3.1. ObiRope Component:**

```yaml
ObiRope (Rope 1):
  Blueprint: 
    - Create hoặc assign existing blueprint
    - Path: 2 control points (Peg1 → Peg2)
    - Resolution: 0.5
    - Thickness: 0.1
  
  Solver: Drag "RopePhysicsSolver" vào đây
  
  Collisions:
    Collision Material: Create ObiCollisionMaterial
    Self Collisions: ✅ ENABLED
    Surface Collisions: ✅ ENABLED
  
  Physics:
    Stretching Scale: 1.1
    Max Bending: 0.02
```

### **3.2. ObiRopeCursor Component:**

```yaml
ObiRopeCursor:
  Source Actor: Drag "Rope 1" (ObiRope)
  Cursor Mu: 1.0        # Ở cuối rope
  Direction: Forward
```

### **3.3. ObiParticleAttachment (First):**

```yaml
ObiParticleAttachment #1:
  Target: Drag "Peg 1" GameObject
  Particle Group: Select first particle group
  Attachment Type: Static
```

### **3.4. ObiParticleAttachment (Second):**

```yaml
ObiParticleAttachment #2:
  Target: Drag "Peg 2" GameObject
  Particle Group: Select last particle group
  Attachment Type: Static
```

### **3.5. ObiRopeExtrudedRenderer:**

```yaml
ObiRopeExtrudedRenderer:
  Section: ObiRopeRoundSection
  Scale: 1
  Material: Your rope material (red/blue/etc.)
```

### **3.6. Set Layer:**
```
Rope 1 GameObject → Layer = "Rope"
```

---

## 🔧 **BƯỚC 4: SETUP ROPE 2** (tương tự Rope 1)

Repeat tất cả steps như Rope 1, nhưng:
- Blueprint path: Peg2 → Peg3
- Attachments: Peg 2 và Peg 3
- Material: Màu khác (nếu muốn phân biệt)

---

## 🎯 **BƯỚC 5: SETUP PEG 1**

### **5.1. RopeTangledPeg Component:**

```yaml
RopeTangledPeg:
  Peg Type: Movable (hoặc Fixed nếu không di chuyển)
  Color Type: 0 (red)
  
  Group: (auto-assigned khi Init)
  Current Slot: (null ban đầu)
```

### **5.2. Sphere Collider:**

```yaml
Sphere Collider:
  Radius: 0.2
  Is Trigger: ☐ false
```

### **5.3. ObiCollider:**

```yaml
Obi Collider:
  Phase: 0
  Thickness: 0.1
```

### **5.4. Visual:**
- Child: CylinderNormal (body của peg)
- Child: Sphere (head của peg)
- Add materials/colors

### **5.5. Set Layer:**
```
Peg 1 GameObject → Layer = "Peg"
```

---

## 🎯 **BƯỚC 6: SETUP PEG 2 & PEG 3**

Repeat steps như Peg 1.

---

## 🎮 **BƯỚC 7: TESTING - 1 ROPE MODE**

### **7.1. Setup để test 1 rope:**

```
Trong Inspector của RopeGroup:
1. Tắt "Rope 2" GameObject (uncheck box bên trái tên)
2. Press Play
```

### **7.2. Expected Behavior:**

```
Console Log:
[RopeGroupItem] No active ropes found... → RopeCount = 1
[RopeGroupItem] RopeGroup setup: 1 rope (Peg1↔Peg2)

Visual:
✅ Rope 1 = Active
❌ Rope 2 = Inactive
✅ Peg 1 = Active
✅ Peg 2 = Active
❌ Peg 3 = Inactive (TỰ ĐỘNG TẮT)
```

### **7.3. Test Drag:**

```
1. Kéo Peg 1 → Rope 1 extend/retract
2. Kéo Peg 2 → Rope 1 extend/retract
3. Peg 3 không kéo được (đã bị tắt)
```

---

## 🎮 **BƯỚC 8: TESTING - 2 ROPES MODE**

### **8.1. Setup để test 2 ropes:**

```
Trong Inspector của RopeGroup:
1. Bật "Rope 2" GameObject (check box bên trái tên)
2. Press Play
```

### **8.2. Expected Behavior:**

```
Console Log:
[RopeGroupItem] RopeGroup setup: 2 ropes (Peg1↔Peg2↔Peg3)

Visual:
✅ Rope 1 = Active
✅ Rope 2 = Active
✅ Peg 1 = Active
✅ Peg 2 = Active
✅ Peg 3 = Active (TỰ ĐỘNG BẬT)
```

### **8.3. Test Drag:**

```
1. Kéo Peg 1 → Chỉ Rope 1 extend/retract
2. Kéo Peg 2 → CẢ Rope 1 VÀ Rope 2 cùng extend/retract
3. Kéo Peg 3 → Chỉ Rope 2 extend/retract
```

---

## 🏭 **BƯỚC 9: SAVE AS PREFAB**

### **9.1. Create Prefab:**

```
1. Drag RopeGroup từ Hierarchy vào folder Assets/Prefabs
2. Tạo 2 variants:
   - RopeGroup_1Rope (Rope2 tắt)
   - RopeGroup_2Ropes (Rope2 bật)
```

### **9.2. Prefab Setup:**

```yaml
RopeGroup_1Rope:
  Rope 1: ✅ Active
  Rope 2: ❌ Inactive
  Rope Count: 1 (hoặc để auto-detect)

RopeGroup_2Ropes:
  Rope 1: ✅ Active
  Rope 2: ✅ Active
  Rope Count: 2 (hoặc để auto-detect)
```

---

## 🔗 **BƯỚC 10: CONNECT VỚI LEVEL MANAGER**

### **10.1. RopeLevelManager Setup:**

```yaml
RopeLevelManager:
  Prefabs:
    Rope Group Prefab: Drag RopeGroup_2Ropes (hoặc RopeGroup_1Rope)
    Slot Prefab: Drag RopeTangledPegSlot prefab
    # ❌ KHÔNG CÓ Peg Prefab nữa!
```

### **10.2. Spawn Logic:**

```csharp
// Code tự động trong RopeLevelManager
async UniTask SpawnRopeGroup(RopeElementData data, int index)
{
    // Spawn RopeGroup prefab
    GameObject ropeGroupObj = Instantiate(ropeGroupPrefab, ropeGroupParent);
    RopeGroupItem ropeGroup = ropeGroupObj.GetComponent<RopeGroupItem>();
    
    // ✅ Pegs đã có sẵn trong prefab, không cần spawn riêng!
    // ✅ RopeGroupItem tự động setup dựa trên ropeCount
    
    ropeGroup.InitFromRopeElementData(data, index);
}
```

---

## 📊 **LOGIC FLOW DIAGRAM**

```
┌─────────────────────────────────────────────┐
│         RopeGroup Awake()                   │
│  1. AutoDetectRopeCount()                   │
│     - Check Rope1.active && Rope2.active    │
│     - Set ropeCount = 1 hoặc 2              │
│                                             │
│  2. SetupRopesByCount()                     │
│     IF ropeCount == 1:                      │
│        ✅ Rope1.SetActive(true)             │
│        ❌ Rope2.SetActive(false)            │
│        ✅ Peg1.SetActive(true)              │
│        ✅ Peg2.SetActive(true)              │
│        ❌ Peg3.SetActive(false) ← TẮT!      │
│                                             │
│     IF ropeCount >= 2:                      │
│        ✅ Rope1.SetActive(true)             │
│        ✅ Rope2.SetActive(true)             │
│        ✅ Peg1.SetActive(true)              │
│        ✅ Peg2.SetActive(true)              │
│        ✅ Peg3.SetActive(true) ← BẬT!       │
└─────────────────────────────────────────────┘

┌─────────────────────────────────────────────┐
│         BeginDrag(peg)                      │
│                                             │
│  IF peg == Peg1:                            │
│     ✅ Drag Rope1 (anchor = Peg2)           │
│                                             │
│  IF peg == Peg2:                            │
│     ✅ Drag Rope1 (anchor = Peg1)           │
│     IF ropeCount >= 2:                      │
│        ✅ Drag Rope2 (anchor = Peg3)        │
│                                             │
│  IF peg == Peg3 && ropeCount >= 2:          │
│     ✅ Drag Rope2 (anchor = Peg2)           │
└─────────────────────────────────────────────┘

┌─────────────────────────────────────────────┐
│         Update() - Rope Extend/Retract      │
│                                             │
│  ✅ Always update Rope1 (nếu active)        │
│                                             │
│  IF ropeCount >= 2:                         │
│     ✅ Update Rope2 (nếu active)            │
└─────────────────────────────────────────────┘
```

---

## 🎯 **USE CASES**

### **Use Case 1: Simple Level (3 pegs, 1 rope)**

```
Setup:
- RopeGroup_1Rope prefab
- Rope2 inactive
- ropeCount = 1

Result:
- Peg1 ↔ Peg2 (rope nối thẳng)
- Peg3 tự động tắt
- Players chỉ kéo Peg1 hoặc Peg2
```

### **Use Case 2: Medium Level (3 pegs, 2 ropes)**

```
Setup:
- RopeGroup_2Ropes prefab
- Rope1 và Rope2 active
- ropeCount = 2

Result:
- Peg1 ↔ Peg2 ↔ Peg3 (rope nối liên tiếp)
- Peg2 là junction point
- Kéo Peg2 ảnh hưởng cả 2 ropes
```

### **Use Case 3: Complex Level (multiple rope groups)**

```
Scene:
- RopeGroup1 (1 rope): Peg1 ↔ Peg2
- RopeGroup2 (2 ropes): Peg3 ↔ Peg4 ↔ Peg5
- RopeGroup3 (1 rope): Peg6 ↔ Peg7

All groups spawn from same prefab variants!
```

---

## ✅ **FINAL CHECKLIST**

```
☐ RopeGroup GameObject created với hierarchy đúng
☐ RopeGroupItem component added
☐ Rope1 & Rope2 setup với ObiRope + ObiRopeCursor
☐ Peg1, Peg2, Peg3 setup với RopeTangledPeg + Colliders
☐ All references assigned trong RopeGroupItem Inspector
☐ Layers set correctly (Rope, Peg)
☐ Test 1-rope mode: Rope2 tắt → Peg3 tự động tắt
☐ Test 2-ropes mode: Rope2 bật → Peg3 tự động bật
☐ Drag test passed cho cả 2 modes
☐ Saved as prefab variants
☐ Connected với RopeLevelManager
☐ Level spawns correctly từ prefab
```

---

## 🚨 **TROUBLESHOOTING**

### **❌ Problem: Peg3 không tắt khi chỉ dùng 1 rope**

```
✅ Fix:
1. Check AutoDetectRopeCount() đang chạy trong Awake()
2. Verify Rope2.gameObject.activeInHierarchy == false
3. Check Console log: "setup: 1 rope (Peg1↔Peg2)"
4. Nếu vẫn lỗi, manually set ropeCount = 1 trong Inspector
```

### **❌ Problem: Kéo Peg2 không drag cả 2 ropes**

```
✅ Fix:
1. Check ropeCount >= 2
2. Verify Peg3.gameObject.activeInHierarchy == true
3. Check BeginDrag() logic trong code
4. Debug log trong BeginDrag(peg2)
```

### **❌ Problem: Rope không attach vào peg**

```
✅ Fix:
1. Check ObiParticleAttachment có target đúng peg
2. Verify Attachment Type = Static
3. Check Peg có ObiCollider component
4. Peg phải có Layer = "Peg"
```

### **❌ Problem: Prefab instance bị override**

```
✅ Fix:
1. Dùng Prefab Variants thay vì modify instance
2. Apply changes về prefab sau khi test
3. Hoặc unpack prefab hoàn toàn để customize
```

---

## 🎉 **DONE!**

System đã sẵn sàng với:
- ✅ Pegs trong prefab (không spawn riêng)
- ✅ Dynamic rope count (1 hoặc 2)
- ✅ Auto enable/disable Rope2 và Peg3
- ✅ Correct topology: Peg1↔Peg2 hoặc Peg1↔Peg2↔Peg3
- ✅ Optimized drag logic
- ✅ Mobile-ready performance

**Next Steps:**
1. Create multiple level prefabs với rope counts khác nhau
2. Setup collision detection
3. Implement win condition
4. Add visual effects và animations
5. Test trên mobile device thực tế!

