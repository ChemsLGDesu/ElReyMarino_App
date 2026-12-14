# DOCUMENTO DE DISEÑO DE APLICACIÓN (GDD v3.0) — EL REY MARINO
**Sistema Móvil de Carta Digital, Menú del Día y Toma de Pedidos Rápida**
- **Local:** Restaurante & Cevichería El Rey Marino — Las Praderas de Pariachi 3era Etapa (Ate, Lima)
- **Teléfono / Pedidos:** 999 014 300
- **Autor / Desarrollador:** James Deyvi Goñe Lozano
- **Plataforma Objetivo:** Android (`.apk` móvil vertical, `1080 x 1920 px`)
- **Motor y Tecnología UI:** Unity 6 (`6000.3.23f1` o `6000.0 LTS`) + C# + UI Toolkit (`UXML` / `USS`) + JSON Local
- **Modo de Operación:** 100% Offline con respaldo exportable CSV

---

## 1. VISIÓN GENERAL Y CONFIGURACIÓN TÉCNICA EN UNITY 6
Aplicación móvil Android 100% offline para digitalizar la carta y acelerar la toma de pedidos en salón, carretas y para llevar. Para garantizar rendimiento nativo y bajo consumo de batería durante todo el turno:
- **Renderizado Bajo Demanda:** Activar `OnDemandRendering.renderFrameInterval` para que Unity solo dibuje cuando haya interacción táctil o desplazamiento.
- **Límite de Cuadros:** `Application.targetFrameRate = 30;` y `Screen.sleepTimeout = SleepTimeout.NeverSleeping;` durante la atención.
- **Compilación Android (`Player Settings`):** Scripting Backend `IL2CPP`, Target Architecture `ARM64`, orientación fija en `Portrait`.

---

## 2. OBJETIVOS DE UX Y REGLAS DE NEGOCIO
1. **Velocidad de 2 Toques:** El mesero no digita nombres ni calcula totales; opera mediante tarjetas táctiles grandes y pestañas de categoría.
2. **Tarifa Dinámica de Menú del Día:**
   - Entrada base (**Chupe de pescado**, **Ensalada de Palta**, **Crema**) $\rightarrow$ Menú completo = **S/. 10.00**.
   - Entrada especial (**Ceviche**) $\rightarrow$ Menú completo = **S/. 12.00**.
   - Incluye Segundo a elección + **Refresco del día (Vaso)** automáticamente.
3. **Operación a Una Mano:** Controles principales, chips de cocina y barra inferior de total/cobro ubicados al alcance del pulgar en pantalla vertical (`1080 x 1920`).
4. **Persistencia Inmediata:** Cada toque guarda el estado de las órdenes en `Application.persistentDataPath` mediante escritura atómica (`.tmp` $\rightarrow$ `.json`) con respaldo `.bak`.

---

## 3. DISTRIBUCIÓN FÍSICA DEL SALÓN Y FLUJOS (CORE LOOPS)

### 3.1. Mapa Visual de Mesas y Carretas (`PanelMesas.uxml`)
En lugar de una lista genérica, la vista principal replica la distribución física real del local + botón de **Para Llevar / Delivery**:

```text
+-------------------------------------------------------+
|              [ + NUEVA ORDEN / PARA LLEVAR ]          |
+-------------------------------------------------------+
|   [ Mesa 4 ]                            [ Mesa 3 ]    |
|   [ Mesa 5 ]                            [ Mesa 2 ]    |
|   [ Mesa 6 ]                            [ Mesa 1 ]    |
|   [ Mesa 7 ]                                          |
+-------------------------------------------------------+
|   |          |                        |          |    |
|   |  Mesa 8  |                        |  Mesa 9  |    |
|   | (Larga)  |                        | (Larga)  |    |
|   |          |                        |          |    |
+-------------------------------------------------------+
|  [Carreta 2]     [    Carreta 1    ]     [Carreta 3]  |
+-------------------------------------------------------+
```
* **Destinos Totales:** `Mesa 1` a `Mesa 9`, `Carreta 1`, `Carreta 2`, `Carreta 3`, y órdenes `Para Llevar / Delivery` (con campo opcional de nombre/teléfono).
* **Estados Visuales de cada tarjeta:** Libre (Crema Arena), Ocupada (borde Coral `#F26419`, muestra cantidad de platos, minutos transcurridos y subtotal `S/.`).

### 3.2. Flujo de Pedido, Casos Borde y Cobro
- **Toma de Pedido:** Seleccionar destino $\rightarrow$ tocar `[+ Armar Menú]` o pestaña de Carta Marina $\rightarrow$ tocar plato (`+1` unidad por toque).
- **Chips Rápidos de Cocina:** `[Sin ají]`, `[Poco ají]`, `[Ají aparte]`, `[Sin cebolla]`, `[Bien cocido]`, `[Para llevar]`.
- **Adición Posterior:** Al abrir una mesa ocupada, los platos recién añadidos muestran etiqueta `[NUEVO]` para dictarlos rápido a cocina.
- **Mover Mesa:** Transfiere todos los ítems de una mesa/carreta ocupada hacia otra libre con 1 toque.
- **Cancelación Segura:** Confirmación rápida para eliminar platos guardados u órdenes completas.
- **Cobro y Vuelto:** Modal con 4 medios de pago (**Efectivo**, **Yape**, **Plin**, **Tarjeta**). En Efectivo incluye botones rápidos (`Monto Exacto`, `S/. 20`, `S/. 50`, `S/. 100`) que calculan el vuelto automáticamente.

---

## 4. ARQUITECTURA DE INTERFAZ EN UI TOOLKIT (`UXML` / `USS`)
Escena única (`MainScene`) con `UIDocument` y `PanelSettings` en modo `Scale With Screen Size` (`1080 x 1920`, `Match = 0.5`).

| Vista / Modal | Archivo UXML | Función Principal |
| :--- | :--- | :--- |
| **0. Portada / Inicio** | `PortadaView.uxml` | Identidad visual (flyer oficial), dirección y Tel: `999 014 300`. Accesos: `[Atender Mesas]`, `[Ver Carta Digital]` (solo lectura), `[Configurar Menú Hoy]`. |
| **Header Global** | `HeaderBar.uxml` | Barra superior fija con logo compacto y pestañas: `[Salón / Mesas (N)]`, `[Menú Hoy]`, `[Caja]`. |
| **1. Panel de Salón** | `PanelMesas.uxml` | Mapa táctil fiel al plano del local (`Mesas 1–9`, `Carretas 1–3`) + sección `Para Llevar`. |
| **2. Toma de Pedido** | `PanelPedido.uxml` | Pestañas horizontales de categorías + grilla de 2 columnas de platos + ticket inferior deslizable con `[-]`/`[+]`, chips y barra fija con `TOTAL` + `[Guardar]` / `[Cobrar]`. |
| **2B. Modal Menú Día** | `ModalMenuRapido.uxml` | Paso 1: Entrada (`S/. 10` o `S/. 12`). Paso 2: Segundo (incluyendo 4 botones separados para Lentejas). Refresco incluido automáticamente. |
| **2C. Modal Cobro** | `ModalCobro.uxml` | Selección de método de pago (`Efectivo`, `Yape`, `Plin`, `Tarjeta`), calculadora rápida de vuelto y confirmación de cierre. |
| **3. Editor Menú Hoy** | `PanelConfigMenu.uxml` | Interruptores (`Toggle`) para activar/desactivar entradas y segundos del día desde el celular + añadir especial del día. |
| **4. Caja e Historial** | `PanelHistorial.uxml` | KPIs del día (Total Vendido, desglose Efectivo/Yape/Plin/Tarjeta, cantidad de menús), historial de tickets y botón `[Exportar CSV / Cerrar Turno]`. |

---

## 5. CATÁLOGO COMPLETO DE PRODUCTOS Y PRECIOS

### 5.1. Menú del Día (Base Referencial: Menú de Lunes)
- **Entradas Base (`S/. 10.00` menú completo):**
  1. `Chupe de pescado`
  2. `Ensalada de Palta`
  3. `Crema`
- **Entrada Especial (`S/. 12.00` menú completo):**
  4. `Ceviche (Entrada)`
- **Segundos — Variantes de Lentejas (4 botones independientes):**
  1. `Lentejas c/ Chicharrón d/ Pollo`
  2. `Lentejas c/ Chicharrón d/ Pescado`
  3. `Lentejas c/ Pollo a la olla`
  4. `Lentejas c/ Pechuga a la plancha`
- **Segundos — Variados (11 opciones):**
  5. `Tallarín c/ pollo + crema`
  6. `Tallarín c/ Cau Cau`
  7. `Pollo a la olla c/ papas`
  8. `Cau Cau c/ Arroz`
  9. `Chicharrón de pescado c/ yucas`
  10. `Chicharrón de pollo c/ papas s.`
  11. `Estofado de Pollo`
  12. `Estofado de Pavita`
  13. `Pollo Frito c/ Papas Doradas`
  14. `Churrasco c/ Papas Sancochadas`
  15. `Pechuga a la plancha c/ papas s.`
- **Bebida Incluida:** `Refresco del día (Vaso)` — `S/. 0.00` (Incluido).

### 5.2. Carta Marina, Combos, Pescados y Refrescos (34 Ítems)
| Categoría | Plato / Combo | Precio (S/.) |
| :--- | :--- | :---: |
| **Ceviches** | Ceviche de pota + chicharrón | 10.00 |
| **Ceviches** | Ceviche Mixto + chicharrón | 15.00 |
| **Ceviches** | Ceviche de Pescado + chicharrón | 17.00 |
| **Ceviches** | Ceviche de Conchas Negras + chicharrón | 18.00 |
| **Ceviches** | Combo Marino 1: Ceviche Mixto + Chilcanito + Media Jarra de Maracuyá | 20.00 |
| **Combinados (Dúos y Trío)** | Arroz c/ Mariscos + Ceviche de Pota | 12.00 |
| **Combinados (Dúos y Trío)** | Tallarín c/ Ceviche de pota | 12.00 |
| **Combinados (Dúos y Trío)** | Arroz c/ Mariscos + Ceviche Mixto | 15.00 |
| **Combinados (Dúos y Trío)** | Arroz c/ Marisco + Ceviche de Pescado | 17.00 |
| **Combinados (Dúos y Trío)** | Trío Marino (Chicharrón + Tallarín + Ceviche) | 18.00 |
| **Chilcano** | Chilcano | 10.00 |
| **Ceviche + Chilcano** | Ceviche de pota + Chilcano | 13.00 |
| **Ceviche + Chilcano** | Ceviche Mixto + Chilcano | 17.00 |
| **Ceviche + Chilcano** | Ceviche de Pescado + Chilcano | 19.00 |
| **Ceviche + Chilcano** | Ceviche de Conchas Negras + Chilcano | 20.00 |
| **Ceviche + Chilcano** | Combo Marino 2: Ceviche Mixto + Arroz c/ Mariscos + Chilcano + Media Jarra de Maracuyá | 25.00 |
| **Dúos + Chilcano** | Arroz c/ Mariscos c/ Ceviche de pota + Chilcano | 14.00 |
| **Dúos + Chilcano** | Arroz c/ Mariscos c/ Ceviche Mixto + Chilcano | 17.00 |
| **Dúos + Chilcano** | Arroz c/ Mariscos c/ Ceviche de Pescado + Chilcano | 19.00 |
| **Dúos + Chilcano** | Conchas Negras + Arroz c/ Mariscos + Chilcano | 25.00 |
| **Dúos + Chilcano** | Combo Especial: Conchas Negras + Chicharrón de Pota + Arroz c/ Mariscos + Chilcano + Gratis Vaso d/ Maracuyá | 30.00 |
| **Chicharrón** | Chicharrón d/ Pota | 12.00 |
| **Chicharrón** | Chicharrón d/ Pescado | 15.00 |
| **Chaufa Marina y Jalea** | Chaufa d/ Pescado | 15.00 |
| **Chaufa Marina y Jalea** | Chaufa d/ Langostino | 17.00 |
| **Chaufa Marina y Jalea** | Jalea | 18.00 |
| **Chaufa Marina y Jalea** | Combo Chaufa-Marisco: Chaufa d/ Mariscos + Vaso de Maracuyá | 20.00 |
| **Pescados** | Cabrilla Frita | 15.00 |
| **Pescados** | Doncella Frita | 15.00 |
| **Pescados** | Cachema Frita | 15.00 |
| **Pescados** | Trucha Frita | 15.00 |
| **Refrescos** | Vaso de Refresco | 1.50 |
| **Refrescos** | Jarra Medio Litro | 4.00 |
| **Refrescos** | Jarra Litro | 8.00 |

---

## 6. ARQUITECTURA DE CARPETAS Y SCRIPTS EN UNITY 6
```text
Assets/ReyMarino/
├── Data/                  # ScriptableObjects por defecto (CartaItemSO, MenuConfigSO)
├── Scripts/
│   ├── Models/            # ItemCartaData, OpcionMenuData, OrdenData, LineaPedidoData, VentaCerradaData, EstadoCajaDia
│   ├── Services/          # StorageService (JSON atómico + .bak), CatalogoSeederService, ExportService (CSV)
│   ├── Controllers/       # AppController, MesasController, PedidoController, MenuEditorController, CajaController
│   └── Utils/             # BatteryOptimizer (OnDemandRendering + 30 FPS + NeverSleeping)
└── UI/
    ├── UXML/              # PortadaView.uxml, MainScreen.uxml, ModalMenuRapido.uxml, ModalCobro.uxml
    └── USS/               # EstilosReyMarino.uss
```

---

## 7. TOKENS DE DISEÑO VISUAL (`EstilosReyMarino.uss`)
- **Turquesa Marino:** `#5BC0BE` (Cabecera, pestañas activas, acentos de marca)
- **Azul Marino Profundo:** `#1C3D86` (Títulos, botones primarios de confirmación/cobro)
- **Crema Arena:** `#FBF6EE` (Fondo general y tarjetas de reposo)
- **Coral / Naranja Vivo:** `#F26419` (Precios `S/.`, mesas ocupadas, botón `+ NUEVA ORDEN`)
- **Verde Esmeralda:** `#16A34A` (Menú incluido, pago confirmado)
- **Gris Pizarra Oscuro:** `#2B2D42` (Texto principal de alta legibilidad)
- **Estándares Táctiles:** `min-height: 88px` en botones de plato, separación `12px`, fuente de plato `26px`, precio en negrita `28px`.