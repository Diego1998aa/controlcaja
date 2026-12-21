# Plan de Implementación, Marcha Blanca y Control de KPIs — ZyncPOS

Este documento define el paso a paso profesional para poner en marcha **ZyncPOS** en el negocio (PC de Caja + Tablets de vendedores), asegurar la trazabilidad total de inventario y dinero, y entregar al dueño **números claros y KPIs de ventas** desde el día 1 de la marcha blanca.

---

## Fase 1: Preparación Previa (Antes de Abrir al Público)

### 1.1 Configuración Inicial del Negocio (`Configuración`)
Antes de registrar la primera venta, ingresar con usuario **Supervisor** a **Configuración**:
1. **Datos del Negocio:** Completar Razón Social, RUT, Giro, Dirección y Teléfono (aparecerán en todos los tickets y cierres de caja).
2. **Operación y Red (`⚙️ Operación y Red`):**
   - Definir **Nombre de Sucursal** (ej. `Casa Matriz`) e **Identificador de Caja** (ej. `Caja 1`).
   - Verificar **IVA (%)** (`19%` por defecto).
   - Mantener desactivado *"Permitir vender productos con stock en 0"* para garantizar control estricto de inventario.
   - Definir **Puerto HTTP** (por defecto `5000`) y, si usan Wi-Fi compartida, asignar un **PIN de Seguridad para Tablets**.
3. **Impresora y Gaveta:** Seleccionar impresora térmica (`58mm` u `80mm`), activar impresión directa si corresponde y probar apertura de gaveta RJ11.
4. **Usuarios y Roles (`Usuarios`):**
   - Crear un usuario individual para cada **Vendedor** (usarán las tablets) y **Cajera/o** (usará la PC).
   - *Regla de oro:* Nadie debe compartir usuario; así la auditoría y los KPIs por vendedor son 100% reales.

### 1.2 Carga Limpia del Inventario (`Inventario` → `Importar` / `Nuevo`)
1. Cargar el catálogo completo con:
   - **Código de Barras** y/o **SKU** (clave para escáner rápido en PC y tablets).
   - **Precio de Compra** (indispensable para calcular **Margen y Utilidad Bruta** en reportes).
   - **Precio de Venta** (IVA incluido).
   - **Stock Actual** (conteo físico inicial) y **Stock Mínimo** (para alertas de reposición).
   - **Categoría** (ordena el catálogo en las tablets y permite ver KPIs por familia de productos).
2. Realizar un **Respaldo Manual** (`Configuración → Respaldos y BD → Crear Respaldo Ahora`) apenas quede cargado el inventario base.

### 1.3 Conexión y Prueba de Tablets (`Conectar Tablets`)
1. En la PC de Caja, ejecutar `HABILITAR_CONEXION_CELULAR.bat` (una sola vez como Administrador) para abrir el puerto en el Firewall de Windows.
2. Abrir **Tablets** en la barra superior de la PC y escanear el código **QR** desde cada tablet conectada al mismo Wi-Fi.
3. En cada tablet:
   - Seleccionar su **Vendedor** en el menú superior.
   - *(Opcional recomendado para escaneo rápido por cámara)*: En Chrome de la tablet, abrir `chrome://flags/#unsafely-treat-insecure-origin-as-secure`, activar **Enabled**, pegar la URL de la caja (ej. `http://192.168.1.X:5000`) y reiniciar Chrome. Con esto el **escáner continuo en vivo** queda operativo.
   - Probar enviar 1 pedido de prueba a Caja y verificar que suene y aparezca en la cola de `MainForm`, luego descartarlo/cancelarlo.

---

## Fase 2: Operación Diaria Durante la Marcha Blanca (7 a 14 días)

El objetivo de la marcha blanca es validar velocidad de atención, stock real y cuadratura exacta sin sorpresas.

### Rutina de Apertura (Mañana)
1. Abrir **ZyncPOS** en la PC de Caja.
2. Realizar **Apertura de Caja** ingresando el **Fondo Inicial** exacto (billetes y monedas en gaveta).
3. Encender las tablets y verificar que el indicador muestre **`Caja Abierta`** en verde.

### Rutina de Venta (Durante el Turno)
1. **En Tablet (Vendedor):**
   - Busca o escanea productos → verifica stock en vivo → ingresa nota opcional (ej. nombre cliente / mesa) → **🚀 ENVIAR A CAJA**.
   - Puede revisar sus pedidos del día en **📋 Pedidos** (estado `PENDIENTE`, `PAGADO` o `CANCELADO`).
2. **En Caja Central (Cajera/o):**
   - Selecciona el pedido entrante de la cola → **Cobrar**.
   - Registra el medio de pago exacto: **Efectivo**, **Tarjeta**, **Transferencia** o **Pago Mixto (Dividido)** (con número de voucher/comprobante).
   - Si hay **ingresos o retiros de efectivo** de caja chica durante el día (ej. pago a proveedor, compra de insumos), registrarlos en **Movimiento de Caja** con motivo obligatorio.
   - Si hay mermas o recepción de mercadería nueva, usar **Ajustar Stock** en Inventario (queda registrado con usuario, fecha y motivo).

### Rutina de Cierre y Cuadratura (Noche)
1. Verificar que no queden pedidos `PENDIENTE` sin cobrar o cancelar en la cola.
2. Abrir **Arqueo y Cierre de Caja (Corte Z)**:
   - Contar el efectivo físico de la gaveta (puede usar la **Calculadora de Billetes y Monedas CLP** integrada).
   - Ingresar el **Efectivo Real Contado** y verificar la **Diferencia** (`$0` = Cuadrada, Sobrante o Faltante).
   - Agregar observaciones si hubo diferencia y confirmar **Cerrar Turno (Corte Z)**.
   - El sistema imprime el ticket Corte Z, guarda el cierre en auditoría y crea automáticamente un **respaldo de la base de datos** (`CierreCaja_TurnoX`).

---

## Fase 3: Rastreo Total y KPIs de Ventas para el Dueño

El dueño puede revisar toda la operación de forma profesional desde los módulos integrados del sistema:

### 1. Indicadores Clave (KPIs) a Medir en Marcha Blanca
| KPI | Dónde verlo en ZyncPOS | Qué le dice al dueño |
| :--- | :--- | :--- |
| **Ventas Totales y Ticket Promedio** | `Reportes` + `Historial de Turnos` | Cuánto se vende por día/turno y cuánto gasta en promedio cada cliente. |
| **Utilidad Bruta y Margen (%)** | `Reportes` (requiere Precio Compra cargado) | Cuánta ganancia real deja lo vendido (Venta − Costo). |
| **Desglose por Medio de Pago** | `Arqueo / Historial de Turnos` | Porcentaje real en Efectivo, Tarjeta (Transbank) y Transferencia. |
| **Diferencia de Caja (Cuadratura)** | `Historial de Turnos` | Control de faltantes/sobrantes por turno y cajero. |
| **Top Productos Más Vendidos** | `Reportes` | Qué productos rotan más para asegurar reposición y promociones. |
| **Rendimiento por Vendedor / Tablet** | `Reportes` / `Pedidos` | Cuántos pedidos y monto genera cada vendedor en sala. |
| **Alertas de Stock Bajo y Vencimientos** | `Inventario` | Qué productos están por agotarse o próximos a vencer (15 días). |

### 2. Trazabilidad y Auditoría Total (Cero Puntos Ciegos)
- **Historial de Movimientos de Inventario (`Inventario → Historial`):** Cada unidad que entra, sale por venta, se anula o se ajusta manualmente queda registrada con `StockAnterior → StockNuevo`, usuario y fecha exacta.
- **Auditoría del Sistema (`Auditoría`):** Registra acciones críticas: aperturas y cierres de caja, anulaciones de ventas, descuentos autorizados por supervisor, cambios de configuración y ajustes de stock.

---

## Checklist de Cierre de Marcha Blanca (Evaluación con el Dueño)

Al completar la primera semana de uso real, revisar junto al dueño:
- [ ] **Cuadratura:** ¿Los cierres de caja (Corte Z) coinciden con el efectivo en gaveta y los vouchers de Transbank/transferencias?
- [ ] **Inventario:** Hacer un conteo físico aleatorio de 10–15 productos de alta rotación y comparar contra el stock del sistema.
- [ ] **Fluidez en Tablets:** ¿La señal Wi-Fi cubre todo el local sin desconexiones? ¿Los vendedores encuentran rápido los productos por categoría o escáner?
- [ ] **Precios de Compra:** ¿Todos los productos tienen su costo ingresado para que los KPIs de rentabilidad sean exactos?
- [ ] **Respaldos:** Verificar que la carpeta de backups automáticos esté guardando copias diarias (y considerar sincronizar esa carpeta a Google Drive / OneDrive como respaldo externo).
