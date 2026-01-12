# 🎯 HƯỚNG DẪN SỬ DỤNG CONTROL POINT TRONG ROPETANGLEDPEG

## 📋 **TỔNG QUAN**

Control Point là điểm attachment thực tế nơi rope sẽ được nối với peg. Thay vì attach trực tiếp vào center của peg, bạn có thể chỉ định một điểm cụ thể (ví dụ: đầu trên, đầu dưới, hoặc một vị trí offset).

### **Lợi ích:**
- ✅ Rope attach vào vị trí chính xác (không phải center)
- ✅ Visual realism cao hơn (rope nối từ đầu peg)
- ✅ Flexible trong level design
- ✅ Dễ dàng điều chỉnh attachment point

---

## 🏗️ **STRUCTURE**

### **RopeTangledPeg Component:**

```csharp
[Header("Rope Attachment")]
[Tooltip("Control point - điểm nối rope với peg")]
public Transform controlPoint;

// Methods:
Vector3 GetControlPointPosition()      // Get world position
Transform GetControlPointTransform()   // Get transform for attachment
void SetControlPoint(Transform point)  // Set programmatically
```

---

## ⚙️ **SETUP TRONG UNITY EDITOR**

### **Cách 1: Sử dụng Center Peg (Mặc định)**

```
Peg GameObject
├─ RopeTangledPeg (Script)
│  └─ Control Point: (null) ← Empty
└─ Visual (mesh)

Result: Rope attach vào transform.position (center của peg)
```

**Khi nào dùng:**
- Peg đơn giản (sphere, cube)
- Rope attach vào center là OK
- Không cần customization

### **Cách 2: Sử dụng Control Point Riêng**

#### **Step 1: Tạo Control Point Child Object**

```
Hierarchy:
Peg GameObject
├─ RopeTangledPeg (Script)
│  └─ Control Point: → Assign "RopeAttachPoint"
├─ Visual (mesh)
└─ RopeAttachPoint (Empty GameObject) ← NEW!
   └─ Position: (0, 0.5, 0) ← Đầu trên của peg
```

#### **Step 2: Setup Control Point Transform**

```
1. Select Peg GameObject
2. Create Empty Child: Right-click → Create Empty
3. Rename: "RopeAttachPoint"
4. Position: 
   - Y = 0.5 (đầu trên)
   - hoặc Y = -0.5 (đầu dưới)
   - hoặc offset tùy ý
```

#### **Step 3: Assign Reference**

```
1. Select Peg GameObject
2. Inspector → RopeTangledPeg Component
3. Control Point field:
   - Drag "RopeAttachPoint" child vào đây
4. Done!
```

---

## 🎨 **USE CASES**

### **Use Case 1: Rope từ đầu trên peg**

```
Peg Structure:
Peg (center at Y=0)
├─ Visual (Cylinder, height=1)
└─ RopeAttachPoint
   └─ Position: (0, 0.5, 0) ← Top of peg

Result: Rope nối từ đỉnh peg, realistic!
```

### **Use Case 2: Rope từ đầu dưới peg**

```
Peg Structure:
Peg (center at Y=0)
├─ Visual
└─ RopeAttachPoint
   └─ Position: (0, -0.5, 0) ← Bottom of peg

Result: Rope nối từ đáy peg (như móc treo)
```

### **Use Case 3: Offset sang bên**

```
Peg Structure:
Peg (center at Y=0)
├─ Visual
└─ RopeAttachPoint
   └─ Position: (0.3, 0, 0) ← Side offset

Result: Rope nối từ bên cạnh peg
```

### **Use Case 4: Multiple Attachment Points**

```
Peg with 2 ropes:
Peg
├─ Visual
├─ RopeAttachPoint1 (0, 0.5, 0) ← Top
└─ RopeAttachPoint2 (0, -0.5, 0) ← Bottom

Setup:
- Rope 1 attach vào RopeAttachPoint1
- Rope 2 attach vào RopeAttachPoint2
```

---

## 💻 **CODE USAGE**

### **1. Get Control Point Position:**

```csharp
RopeTangledPeg peg = GetComponent<RopeTangledPeg>();

// Get world position của control point
Vector3 attachPos = peg.GetControlPointPosition();

// Nếu có control point: returns controlPoint.position
// Nếu không: returns transform.position
```

### **2. Get Control Point Transform (for Attachment):**

```csharp
RopeTangledPeg peg = GetComponent<RopeTangledPeg>();

// Get transform để attach
Transform attachTarget = peg.GetControlPointTransform();

// Use for ObiParticleAttachment
attachment.target = attachTarget;
```

### **3. Set Control Point Programmatically:**

```csharp
RopeTangledPeg peg = GetComponent<RopeTangledPeg>();
Transform myControlPoint = transform.Find("RopeAttachPoint");

// Assign control point
peg.SetControlPoint(myControlPoint);
```

### **4. Check if Has Control Point:**

```csharp
RopeTangledPeg peg = GetComponent<RopeTangledPeg>();

if (peg.controlPoint != null)
{
    Debug.Log("Peg has custom control point!");
}
else
{
    Debug.Log("Using peg center as attachment point");
}
```

---

## 🔧 **INTEGRATION VỚI BLUEPRINT CREATION**

### **RopeGridSystem Usage:**

Code đã tự động sử dụng control point:

```csharp
// ✅ GET CONTROL POINT POSITIONS
Vector3 controlPoint1 = ropeGroup.Climber1.GetControlPointPosition();
Vector3 controlPoint2 = ropeGroup.Climber2.GetControlPointPosition();

// ✅ CREATE BLUEPRINT với control points
StartCoroutine(CreateBlueprintForRope1(ropeGroup, controlPoint1, controlPoint2));

// ✅ SETUP ATTACHMENTS với control point transforms
attachment.target = ropeGroup.Climber1.GetControlPointTransform();
```

**Benefits:**
- Blueprint path tính từ control point (không phải center)
- Attachments target control point (chính xác hơn)
- Visual rope placement tốt hơn

---

## 📊 **SO SÁNH: CENTER VS CONTROL POINT**

| Aspect | Without Control Point | With Control Point |
|--------|----------------------|-------------------|
| **Attachment** | Center của peg | Custom position |
| **Visual** | Rope từ center | Rope từ đầu peg |
| **Flexibility** | Fixed | Customizable |
| **Setup** | Easy (default) | Need child object |
| **Realism** | OK | Excellent ✅ |
| **Use Case** | Simple pegs | Detailed pegs |

---

## 🎮 **EXAMPLE PREFAB SETUP**

### **Simple Peg (No Control Point):**

```
SimplePeg Prefab
├─ Transform (0, 0, 0)
├─ RopeTangledPeg
│  ├─ Peg Type: Movable
│  └─ Control Point: (null) ← Use center
├─ Sphere Collider (radius: 0.2)
├─ ObiCollider
└─ Visual
   └─ Sphere Mesh

Result: Rope attach tại (0, 0, 0) - center
```

### **Advanced Peg (With Control Point):**

```
AdvancedPeg Prefab
├─ Transform (0, 0, 0)
├─ RopeTangledPeg
│  ├─ Peg Type: Movable
│  └─ Control Point: → RopeTop ← Custom!
├─ Sphere Collider
├─ ObiCollider
├─ Visual
│  ├─ Cylinder (body, height: 1)
│  └─ Sphere (head, at top)
└─ RopeTop (Empty)
   └─ Position: (0, 0.6, 0) ← Attachment point

Result: Rope attach tại (0, 0.6, 0) - top of peg
```

---

## 🔍 **DEBUG & VISUALIZATION**

### **Show Control Point in Scene View:**

Thêm vào RopeTangledPeg:

```csharp
private void OnDrawGizmos()
{
    if (controlPoint != null)
    {
        // Draw sphere tại control point
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(controlPoint.position, 0.1f);
        
        // Draw line từ peg center đến control point
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, controlPoint.position);
    }
}
```

**Result:**
- Yellow sphere = control point location
- Cyan line = offset từ center

---

## ⚠️ **COMMON MISTAKES**

### **❌ Mistake 1: Control Point không là child**

```
✅ WRONG:
Peg
RopeAttachPoint (separate, not child)

✅ CORRECT:
Peg
└─ RopeAttachPoint (child of Peg)
```

**Why:** Control point cần follow peg khi di chuyển!

### **❌ Mistake 2: Quên assign reference**

```
✅ Check:
- Control Point field != null
- Transform assigned correctly
- Child object exists
```

### **❌ Mistake 3: Control Point quá xa center**

```
✅ Avoid:
Position: (10, 10, 10) ← Too far!

✅ Use:
Position: (0, 0.5, 0) ← Reasonable offset
```

**Why:** Quá xa sẽ gây physics issues!

---

## 📝 **BEST PRACTICES**

### **1. Naming Convention:**

```
✅ GOOD:
- RopeAttachPoint
- RopeTop
- RopeBottom
- AttachPoint_Top

❌ BAD:
- Point
- P1
- temp
```

### **2. Position Guidelines:**

```
For vertical peg (height = 1):
- Top: (0, 0.5, 0)
- Center: (0, 0, 0) - default
- Bottom: (0, -0.5, 0)

Offset: Keep within [-1, 1] range
```

### **3. Organize Hierarchy:**

```
✅ GOOD:
Peg
├─ Components (Script, Collider)
├─ Visual (child)
└─ Attachment Points (child)
   ├─ RopeTop
   └─ RopeBottom

❌ BAD:
Peg (everything flat, messy)
```

---

## ✅ **TESTING CHECKLIST**

```
☐ Control Point child object created
☐ Position set correctly (Y offset)
☐ Reference assigned in Inspector
☐ Gizmos show control point (if added)
☐ Test spawn rope group
☐ Console log shows control point position
☐ Rope attaches at correct position
☐ Rope follows control point khi drag peg
☐ No physics issues
☐ Visual looks good
```

---

## 🎉 **EXAMPLE COMPLETE SETUP**

```
PegPrefab_WithControlPoint
│
├─ Transform
│  └─ Position: (0, 0, 0)
│
├─ RopeTangledPeg Component
│  ├─ Peg Type: Movable
│  ├─ Color Type: 0
│  └─ Control Point: → RopeAttachTop
│
├─ Sphere Collider
│  └─ Radius: 0.25
│
├─ ObiCollider
│  └─ Thickness: 0.1
│
├─ Rigidbody
│  ├─ Mass: 1
│  └─ Is Kinematic: false
│
├─ Visual Group (child)
│  ├─ CylinderBody
│  │  ├─ Scale: (0.4, 0.5, 0.4)
│  │  └─ Material: PegMaterial
│  └─ SphereHead
│     ├─ Position: (0, 0.5, 0)
│     ├─ Scale: (0.5, 0.5, 0.5)
│     └─ Material: PegMaterial
│
└─ RopeAttachTop (child, Empty) ← CONTROL POINT
   └─ Position: (0, 0.6, 0) ← Top of sphere head
```

**Console Output khi spawn:**

```
[GridSystem] Peg1 positioned at (-1.5, 0, -1.5)
[GridSystem] Control Point 1: (-1.5, 0.6, -1.5) ← ✅ 0.6 higher!
[GridSystem] Peg2 positioned at (0.5, 0, -1.5)
[GridSystem] Control Point 2: (0.5, 0.6, -1.5) ← ✅ 0.6 higher!
[GridSystem] Blueprint created from control points
```

---

## 🚀 **READY TO USE!**

Control Point system giờ đã:
- ✅ Integrated vào RopeTangledPeg
- ✅ Auto-used trong blueprint creation
- ✅ Auto-used trong attachment setup
- ✅ Fallback to center if null
- ✅ Flexible và easy to setup

**Tạo prefab với control point và test ngay!** 🎮

