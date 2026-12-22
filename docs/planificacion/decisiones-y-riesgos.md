# Decisiones de arranque riesgos y responsabilidades

Versión 0.1 · Propuesta de arranque · 6 de noviembre de 2026.

Cada fila indica el estado de la decisión o la entrega antes de la que debe resolverse. Las recomendaciones pendientes se contrastan con las personas responsables.

## Registro de decisiones

| ID | Decisión | Recomendación inicial | Responsable propuesto | Momento límite |
| --- | --- | --- | --- | --- |
| DC01 | Alcance asociativo y multitenancy | Plataforma multitenant para grupos de SCLM con tematización y aislamiento lógico; Lestonnac 330 como piloto de implantación | Promotor y SCLM | Antes de cerrar E0 |
| DC02 | Web pública en el piloto | **Cerrada por DC11:** la web pública se construye en la nueva plataforma (E4) | Producto y Coordinación | Resuelta |
| DC03 | Hosting, base, archivos y correo | .NET 10 soportado, PostgreSQL, objetos privados y proveedor observable | Técnica y operación | Selección en E0; configuración antes de E1 |
| DC04 | Censo de personas y familias | **Aprobada el 25/11/2026:** el piloto incluye censo persistente, tutelas con permisos individuales, número de socio ASDE y rama por ronda. Secretaría gestiona el censo administrativo y las admisiones del grupo. El acceso sanitario requiere una capacidad propia de Familia o Kraal. La definición de quién figura en el libro de socios se concreta en #59. | Coordinación | Resuelta (#56 y #57) |
| DC05 | Formularios históricos abiertos | **Cerrada por DC11:** no aplica; no se importan formularios anteriores | Secretaría | Resuelta |
| DC06 | Privacidad y conservación | Ratificar finalidades, proveedores, textos y periodos | Responsable del tratamiento y asesoría | Antes de usar datos reales |
| DC07 | Mejoras de control | Motivo de corrección, MFA y validación editorial unificada | Administración y Coordinación | Antes de aceptar sus casos de uso |
| DC08 | Volumen, disponibilidad y recuperación | Medir datos y coste de objetivos RNF | Operación y promotor | Antes de contratar y validar carga |
| DC09 | Personalización y tematización | Tokens CSS validados, pañoleta SVG y contraste WCAG 2.2 AA por tenant | Equipo editorial y diseño | Antes de cerrar E4 |
| DC10 | Presupuesto, repositorio y aceptación | Entregas pequeñas, responsables de revisión y flujo Git acordado | Promotor y responsables | Antes de planificar implementación comprometida |
| DC11 | Migración y convivencia con WordPress | **Aprobada el 24/11/2026:** la plataforma arranca con datos nuevos; no se migran datos ni se convive con WordPress. Se retiran RF15, RF54, RF68–RF70, PA15, IN02, BL12, el plan de migración y los riesgos R03, R04 y R06; DC02 y DC05 quedan cerradas (issue #54) | Promotor | Resuelta |
| DC12 | Administración, Coordinación y relevo de cuentas privilegiadas. Preguntas 1, 2, 8 y 12 | Confirmar qué acciones administra cada rol, las reglas de sucesión y qué correcciones o exportaciones requieren aprobación. Mantener una cuenta administradora activa antes de cambiar los permisos actuales. | Equipo directivo y responsable técnico | Pendiente · antes de entregar el panel de cuentas o trasladar las facultades compartidas |
| DC13 | Facultades y cobertura de sección. Preguntas 3 y 10 | Resolver si el coordinador conserva las bajas y reactivaciones de su rama, quién edita el DNI y cómo se cubren temporalmente otras ramas o actividades. | Coordinación y Secretaría | Pendiente · antes de cerrar el alcance de #74 y de las mutaciones del censo por rama |
| DC14 | Revisión de inscripciones y validación de pagos. Preguntas 4 y 5 | Acordar si valida Tesorería, si también valida el Kraal en su ámbito y qué estado económico consulta Secretaría. | Coordinación, Secretaría y responsable de Tesorería | Pendiente · antes de aplicar la nueva autorización de pagos y cerrar #76 |
| DC15 | Alcance sanitario e impresión. Pregunta 6 | Evaluar alertas de rama, dossier de actividad y ficha completa por separado. Acordar campos, responsabilidad, impresión y vigencia del acceso. | Equipo directivo, Coordinación y responsable del tratamiento | Pendiente · antes de habilitar el resumen imprimible de #73 y las nuevas concesiones sanitarias |
| DC16 | Tutelas y acceso al alcanzar la mayoría de edad. Preguntas 7 y 9 | Definir quién consulta o modifica cada trámite cuando hay varias tutelas, cómo se vincula la cuenta del educando y qué acceso histórico corresponde. | Secretaría y responsable del tratamiento | Pendiente · antes del acceso compartido a trámites o del nuevo perfil adulto |
| DC17 | Roles nuevos y permisos delegables. Pregunta 11 | Partir de roles base y delegaciones concretas. Acordar qué responsabilidades recurrentes justifican otro rol o una configuración por grupo. | Equipo directivo y Producto | Pendiente · antes de añadir perfiles configurables o delegaciones nuevas |

Las preguntas y los casos de contraste se detallan en la [matriz de roles y permisos](../architecture/matriz-roles-y-permisos.md#preguntas-para-contrastar-la-matriz). Los hitos de DC12–DC17 son momentos límite propuestos. La fecha se registra al confirmar cada acuerdo.

Para cerrar una DC se registrarán respuesta, fecha, persona, motivo, RF/RNF afectados y documentos actualizados. Las ADR técnicas se mantienen en su [registro](../architecture/decisiones-arquitectura.md).

## Propuestas de fase 1 para el equipo directivo

Las cuatro decisiones están pendientes de acuerdo. En cada caso se propone una regla para el piloto y un ejemplo para comprobar si encaja con el trabajo del grupo.

### DC12 · Repartir Administración y Coordinación

**Propuesta.** Administración gestiona las cuentas, concede y retira roles de grupo, mantiene los ajustes transversales y puede consultar la auditoría general. Coordinación dirige el Kraal, las actividades, el censo operativo y las admisiones del grupo. Conserva el nombramiento y traslado de responsables de sección entre cuentas ya habilitadas. Secretaría lleva el censo administrativo, incluidas las tutelas, los identificadores y ASDE. Administración puede intervenir en esos módulos desde sus flujos habituales, con las mismas reglas de historial. Coordinación puede consultar el historial de los recursos que gestione.

Antes de aplicar el reparto, cada grupo activo debe tener un Admin habilitado. El relevo de Administración se registra y protege a la última cuenta administradora activa, incluso ante bajas concurrentes. La recuperación excepcional se tramita a nivel federativo. Una persona que ejerza dos responsabilidades puede tener los dos roles.

**Acordar en la reunión.** ¿Qué actuación administrativa necesita hacer Coordinación de forma autónoma cuando Secretaría o Administración no está disponible? Concretar la acción y el alcance antes de concederla.

**Caso de comprobación.** Coordinación puede cambiar a una scouter de rama. La concesión del rol de Secretaría la realiza Administración y queda auditada.

### DC13 · Facultades del coordinador de sección

**Propuesta.** Mantener la capacidad que ya existe para que el coordinador tramite altas por admisión, bajas y reactivaciones en su rama. Registrar fecha efectiva, actor y el motivo de la baja. Secretaría puede consultar esos movimientos y corregirlos si procede. El DNI completo, su corrección y el identificador ASDE se reservan a Secretaría y Administración. El coordinador conserva la edición de los datos operativos de su rama. Los traslados entre ramas los gestiona Coordinación con alcance de grupo o Secretaría en el censo, según el trámite.

Esta recomendación conserva las bajas y reactivaciones que ya permite el código. La fila de censo de la matriz ofrece otra opción para el piloto: que quien coordina la sección comunique la baja y Secretaría la formalice.

**Acordar en la reunión.** ¿La persona que coordina una rama está facultada para formalizar una baja de todo el grupo, o debe abrir la solicitud y dejar la resolución a Secretaría? Confirmar también quién cubre temporalmente una segunda rama. La propuesta de partida mantiene una rama habitual y una cobertura acotada cuando haga falta.

**Caso de comprobación.** Manada tramita una baja de Manada con fecha y motivo. Una baja de Tropa se deriva a quien tenga alcance sobre esa rama. Para corregir un DNI se recurre al censo administrativo.

### DC14 · Revisar una inscripción y validar su pago

**Propuesta.** Separar la revisión de la solicitud, la consulta del estado de pago, la apertura del justificante y la validación o reversión del cobro. Tesorería y Administración validan y revierten cuotas y pagos de actividades del grupo. Secretaría consulta los estados y pendientes de las cuotas que necesita para el censo. El Kraal autorizado revisa su inscripción y consulta el estado del pago.

Si el equipo necesita que el Kraal también valide pagos de actividades, se propone conceder esa facultad expresamente a coordinadores designados, limitada a su rama, a las actividades autorizadas y al plazo de revisión acordado. Debe abarcar el justificante necesario para validar. Las cuotas anuales y la reversión de cobros se quedan en Tesorería y Administración. Así se concreta la propuesta de validación por ambos equipos recogida en [#70](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/70).

**Acordar en la reunión.** Para una salida de rama, ¿basta con que el Kraal vea el estado de pago o necesita validarlo en un caso concreto? Confirmar si Tesorería puede atender ese caso a tiempo y quién rectifica una validación errónea.

**Caso de comprobación.** En un campamento de varias ramas, Manada revisa sus inscripciones. Tesorería valida el cobro. Si se aprueba una delegación, un coordinador designado de Manada puede validar su parte y queda registrado quién lo hizo.

### DC15 · Acceso sanitario por finalidad

**Propuesta.** Aplicar tres permisos distintos.

| Permiso | Destinatarios y alcance propuestos |
| --- | --- |
| Alertas sanitarias de rama | Personal del Kraal responsable de esa rama, mientras su asignación esté vigente. Vista operativa con los datos de cuidado y contacto acordados para #73. |
| Dossier sanitario de actividad | Responsables designados para esa actividad y los participantes a su cargo. Se habilita desde la preparación autorizada y termina con el cierre de la actividad o la retirada de la asignación, lo que ocurra primero. |
| Ficha médica completa | Familia con tutela vigente y acceso al portal para ese educando. Una lectura completa por el Kraal requeriría una concesión específica sobre el expediente y una necesidad definida por el grupo. |

La impresión se concede por separado al responsable designado para la salida, con una copia reducida a los datos acordados y un registro de quién la obtuvo. Antes de habilitarla, acordar quién custodia la copia y cómo se retira después de usarla. Estas facultades sanitarias se conceden por una tutela o una responsabilidad del Kraal según DC04. La auditoría registra la consulta o impresión con su ámbito, sin guardar el contenido clínico.

**Acordar en la reunión.** Para un campamento con varias ramas, ¿qué información necesita cada responsable, quién debe poder imprimirla y en qué situación hace falta consultar la ficha completa? Confirmar el circuito con el responsable del tratamiento. [Resumen sanitario, #73](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/73)

**Caso de comprobación.** Una scouter de Manada consulta las alertas de su rama. Una persona designada para atender a varios participantes del campamento consulta solo el dossier correspondiente a esos participantes. El acceso temporal termina al cerrar la actividad.

## Riesgos iniciales

| ID | Riesgo y efecto | Prevención | Señal y respuesta | Prioridad |
| --- | --- | --- | --- | --- |
| R01 | Introducir pasos económicos rígidos que bloqueen la entrega de pedidos | RF50 a RF53 y PA07 | Aparecen importe confirmado o verificación de pago: corregir alcance | Alta |
| R02 | Acceso a documentos de otra familia, sección u organización | Política por recurso y pruebas negativas | Descarga o metadato ajeno: detener habilitación afectada y corregir | Crítica |
| R05 | Duplicación o pérdida al reintentar | Clave persistida, versión y preparación | Foto duplicada o reemplazo perdido: añadir regresión y corregir | Alta |
| R07 | Hosting sin soporte o recuperación suficiente | Prototipo y ensayo de restauración | RPO/RTO o privacidad no demostrados: cambiar propuesta o servicio | Alta |
| R08 | Retención o consentimiento asumidos | DC06 y evidencia legal versionada | Campo sin origen o plazo universal sin base: devolver a revisión | Alta |
| R09 | Construcción del CMS retrasa portal | Separar E4 y concretar DC09 | Aumenta backlog editorial sin uso real: repriorizar | Media |
| R10 | Correo falla sin aviso operativo | Outbox, reintentos y panel de fallos | Tareas antiguas o fallidas: alerta y recuperación | Alta |
| R11 | PWA, censo o SaaS amplían el piloto | Cambio de alcance explícito | Nuevos actores o flujos sin RF: registrar incremento | Media |
| R12 | Código verde sin prueba móvil real | Guion visual y dispositivo físico | Solo emulación o tests auxiliares: mantener PA pendiente | Alta |

## Criterios para tratar incidencias

Bloquean una función la exposición de datos, corrupción o pérdida documental, incapacidad de tramitar el recorrido esencial, falta de conciliación o imposibilidad de recuperar el sistema dentro del objetivo acordado. Los defectos visuales menores se registran con su impacto; los que impiden teclado, comprensión o completar un formulario son funcionales y pueden bloquear el recorrido.

## Responsabilidad de los cambios

Producto acepta cambios de alcance y prioridad; Coordinación valida los recorridos; técnica revisa arquitectura e integridad; operación acepta recuperación y despliegue; privacidad ratifica tratamientos. Un cambio documentará beneficio, coste, RF afectados, prueba, migración y decisión antes de incorporarlo al incremento comprometido.
