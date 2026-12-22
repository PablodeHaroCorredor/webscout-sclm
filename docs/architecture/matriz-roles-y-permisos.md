# Matriz de roles y permisos de WebScout

Propuesta para revisar con el equipo del grupo · 26 de noviembre de 2026.

La matriz describe los permisos que se proponen para el piloto. Cada fila indica la acción, quién puede realizarla y sobre qué recursos. Para las acciones privadas de un grupo, el servidor comprueba la cuenta activa, la pertenencia a ese grupo y la concesión vigente para el recurso.

## Roles y funciones

| Perfil | Estado | Alcance propuesto |
| --- | --- | --- |
| **Familia** | Rol existente | Sus educandos, inscripciones y pedidos según la tutela, la autoría y los permisos de cada trámite. |
| **Educando mayor de edad** | Perfil previsto en RF02. Forma de asignación pendiente | Su ficha y sus propios trámites. Se vincula a su expediente mediante una comprobación de identidad y una acción explícita. |
| **Scouter** | Rol existente | Operación del Kraal en su rama vigente y las actividades que tenga asignadas. |
| **Coordinador de sección** | Función de Scouter existente en el modelo. Gestión pendiente | Amplía las acciones del Scouter en su rama vigente. El nombramiento y la revocación se desarrollan en [#74](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/74). |
| **Coordinación** | Rol existente | Operación del Kraal para todas las ramas y supervisión de la actividad del grupo. |
| **Secretaría** | Rol existente | Censo administrativo, pertenencia, contactos, tutelas y admisiones del grupo. [#57](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/57) |
| **Tesorería** | Nuevo rol propuesto | Cuotas, cobros, revisión de justificantes y presupuestos con las proyecciones de datos necesarias para esas operaciones. [#76](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/76) |
| **Administración** | Rol existente. Se propone concretar sus facultades | Gestiona cuentas, permisos, configuración, auditoría y operaciones administrativas de todos los módulos del grupo conforme a las reglas de cada recurso. |
| **SuperAdmin** | Rol existente | Alta y gestión de organizaciones, soporte de plataforma y recuperación del acceso administrativo del grupo. Las operaciones de soporte que requieran datos de un grupo deben identificar el grupo y la acción autorizada. |

Las personas visitantes pueden consultar el contenido publicado y enviar solicitudes públicas. Un cargo de junta como Presidencia o Tesorería registra la responsabilidad y su vigencia. La cuenta obtiene acceso al asignarle los permisos correspondientes de forma explícita. [Cargos de junta y actas, #68](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/68)

## Cuentas, roles y asignaciones

| Acción | Quién puede hacerla | Condición |
| --- | --- | --- |
| Consultar y editar su perfil y recuperar acceso | Titular de la cuenta | La edición directa abarca los campos de perfil habilitados. El cambio de correo requiere la verificación indicada en la fila de gestión de cuentas. |
| Buscar cuentas y consultar su estado, roles y asignaciones | Administración | Cuentas de su grupo. Coordinación consulta el directorio operativo del Kraal y Secretaría el estado de las cuentas necesarias para sus tutelas. |
| Invitar cuentas, reenviar invitaciones, iniciar una recuperación o corregir el correo | Administración | La invitación o recuperación caduca y solo se usa una vez. El titular confirma el cambio de correo mediante un canal verificado. |
| Invitar a un tutor o vincularle una cuenta existente | Secretaría y Administración | Sobre un educando del grupo, tras comprobar identidad y relación. La invitación concede únicamente los permisos de tutela confirmados. |
| Desactivar o reactivar una cuenta | Administración | Conserva el historial y los vínculos registrados. Al desactivar, el servidor rechaza la siguiente operación privada de la cuenta. Reactivar la cuenta exige revisar sus accesos vigentes. |
| Conceder o retirar Scouter, Secretaría, Tesorería o Coordinación | Administración | Solo a otras cuentas de su grupo. Las asignaciones operativas de rama y los permisos de tutela se comprueban y gestionan en sus propios flujos. |
| Nombrar coordinadores de sección y asignar o mover scouters | Coordinación y Administración | Una rama vigente por persona en el piloto. El cambio cierra la asignación anterior y registra la nueva. La cuenta debe tener el rol de Scouter para ejercer la función. |
| Asignar y retirar scouters de la propia sección | Coordinador de sección | Solo sobre cuentas habilitadas como Scouter. Un traslado desde otra rama corresponde a Coordinación o Administración. El nombramiento de coordinadores sigue la fila anterior. |
| Conceder, retirar o transferir Administración | Administración | Operación protegida y auditada sobre otra cuenta activa del grupo. Una transferencia habilita al sucesor y retira el acceso del saliente en la misma operación. Se protege al último Admin activo en cambios de rol, desactivaciones y operaciones concurrentes. |
| Habilitar el primer Admin o recuperar la administración de un grupo | SuperAdmin | Acción federativa registrada para una organización concreta y una identidad verificada según su procedimiento de alta o recuperación. |
| Conceder un permiso temporal o delegado | Administración | Solo a otra cuenta y dentro del catálogo y alcances delegables. Se registra destinatario, alcance, motivo, vigencia y quién lo concedió. Los datos sanitarios requieren además que el destinatario tenga la responsabilidad aplicable. |

Referencia funcional para asignaciones y revocación durante una sesión abierta. [#74](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/74) · [Política de seguridad](politica-seguridad-y-permisos.md)

## Censo, pertenencia y admisiones

| Acción | Quién puede hacerla | Condición |
| --- | --- | --- |
| Consultar fichas propias o vinculadas | Familia y educando mayor de edad | El tutor necesita acceso al portal en esa tutela. El perfil adulto usa su propio expediente vinculado. |
| Consultar el censo operativo del Kraal | Scouter, coordinador de sección, Coordinación y Administración | Scouter y coordinador de sección se limitan a su rama. Coordinación y Administración consultan el grupo. Los campos sanitarios se rigen por sus propias filas. |
| Consultar y corregir datos administrativos, incluidos DNI/NIE y número ASDE | Secretaría, Administración y Coordinación | Grupo propio. Se audita la modificación sin copiar el documento al evento. |
| Tramitar alta, baja, reactivación y cambios de rama por ronda | Secretaría, Administración y Coordinación | Grupo propio. Se conserva el historial de periodos y la rama de cada ronda. |
| Corregir datos operativos del educando y comunicar una baja | Coordinador de sección | En su rama. El piloto propone mantener la tramitación administrativa de la pertenencia y los identificadores en la ficha de Secretaría. |
| Gestionar una tutela | Secretaría y Administración | Permisos por educando y tutor. Especificar acceso al portal, autorización de actividades y comunicaciones de forma independiente, con acceso al portal como condición para autorizar actividades. |
| Importar ASDE, revisar diferencias y emitir certificados de pertenencia | Secretaría y Administración | Previsualización, selección y trazabilidad del lote o del documento emitido. |
| Exportar el censo y el libro de socios | Secretaría y Administración | Proyección administrativa. Los criterios de quién figura en el libro se concretan en [#59](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/59). |
| Consultar y tramitar admisiones | Secretaría, Administración, Coordinación y coordinador de sección | Los tres roles de grupo tramitan todas sus ramas. El coordinador de sección opera en su rama, incluida la rama de destino al incorporar al educando. |

## Actividades, inscripciones y salud

| Acción | Quién puede hacerla | Condición |
| --- | --- | --- |
| Consultar actividades publicadas y tramitar una inscripción | Familia y educando mayor de edad | Dentro de su audiencia y plazo. La familia necesita acceso al portal y permiso de autorización para ese educando. |
| Consultar una inscripción familiar y aportar correcciones o justificantes | Cuenta titular del trámite | La autorización se comprueba sobre el trámite, el archivo vinculado y, si procede, la tutela vigente. La posibilidad de acceso compartido entre tutores requiere una regla explícita. |
| Preparar y editar borradores de actividades | Scouter, coordinador de sección, Coordinación y Administración | Scouter edita los borradores propios en su alcance. Los responsables gestionan los borradores de su sección o del grupo, según el rol. |
| Publicar, modificar o cerrar una actividad | Coordinación y Administración | En su grupo. La publicación de ámbito más reducido podrá delegarse a un responsable de sección cuando se acuerde. |
| Revisar inscripciones y pedir subsanación | Coordinador de sección, Coordinación y Administración | Solo respuestas dentro de la rama o grupo permitido, incluso cuando la actividad tenga varias ramas. La revisión se puede proponer como facultad delegable a un Scouter. |
| Registrar asistencia | Scouter o responsable asignado a la actividad, Coordinación y Administración | Solo participantes que correspondan a su responsabilidad en la actividad. Registro de asistencia y consulta sanitaria se autorizan por separado. |
| Leer y actualizar la ficha médica familiar | Familia con tutela vigente y acceso al portal. Educando mayor de edad sobre su expediente | La tutela se verifica para el educando concreto. Aplican las reglas de vigencia, autoría y versionado de la ficha. |
| Consultar alertas sanitarias de la rama | Personal del Kraal con responsabilidad vigente en la rama y permiso sanitario | Proyección operativa con la información necesaria para el cuidado. La impresión o exportación requiere una capacidad específica y queda auditada. |
| Consultar el dossier sanitario de una actividad | Personal autorizado para la atención de sus participantes | Limitado a los participantes encomendados y al periodo de preparación y atención acordado. El permiso sanitario se evalúa también para Coordinación y Administración. |

El alcance, los campos y las condiciones de impresión del resumen sanitario se concretan en [#73](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/73). La regla aprobada de acceso sanitario se recoge en [DC04](../planificacion/decisiones-y-riesgos.md).

## Cuotas, pagos y pedidos

| Acción | Quién puede hacerla | Condición |
| --- | --- | --- |
| Consultar sus cuotas, pagos y pedidos | Familia y educando mayor de edad | Solo obligaciones o trámites accesibles a esa cuenta. Cada justificante requiere permiso sobre su vínculo. |
| Consultar el estado de la cuota en el censo | Secretaría y Administración | Estado administrativo necesario para el censo. La gestión de importes, cobros y justificantes se evalúa aparte. |
| Configurar cuotas, descuentos y presupuestos. Registrar o corregir cobros | Tesorería y Administración | Grupo propio, con trazabilidad de importes, ronda y acción. [Cuotas, #62](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/62) |
| Revisar pagos, validar o anular una validación y descargar justificantes | Tesorería y Administración | Permiso sobre el pago, su archivo y la acción concreta. Se registra quién valida o revierte. La posible validación por el Kraal queda como decisión del piloto. |
| Consultar y exportar libro de cobros | Tesorería y Administración | Proyección económica de su grupo. La exportación se autoriza y registra como acción propia. |
| Crear y seguir un pedido | Familia y educando mayor de edad | Sus propios pedidos y sus estados. |
| Consultar y gestionar pedidos de otras cuentas | Coordinador de sección, Coordinación y Administración | Un coordinador solo ve los pedidos de educandos de su rama. Los pedidos sin educando van a Coordinación y Administración. La misma regla rige en comprobantes y exportaciones. [Pedidos, #71](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/71) |
| Gestionar catálogo, tallas y disponibilidad | Administración | Puede eliminar un elemento sin referencias. El elemento utilizado se archiva y se conservan los pedidos asociados. |

## Comunicaciones, configuración y soporte

| Acción | Quién puede hacerla | Condición |
| --- | --- | --- |
| Leer avisos, fotos y archivos privados | Cuenta destinataria según la audiencia | La autorización cubre el recurso, sus archivos y sus versiones. La visibilidad de las fotos respeta los permisos y consentimientos aplicables. |
| Crear avisos y trabajar en el tablón de sección | Scouter y coordinador de sección. Coordinación y Administración en el ámbito del grupo | Audiencia y tareas de su alcance. La asignación de tareas conserva autor, responsable y cambios. [Tablón, #77](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/77) |
| Enviar una circular oficial | Secretaría, Coordinación y Administración | La vista previa muestra la audiencia efectiva. El envío respeta los permisos de comunicación y registra destinatarios y resultado conforme al flujo de [#64](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/64). |
| Publicar noticias y editar páginas públicas | Administración. Coordinación publica noticias del grupo | Publicar, editar contenido ajeno y modificar la estructura del sitio son acciones independientes. La publicación editorial puede ser una facultad delegada. |
| Cambiar identidad, contactos, configuración institucional y ajustes transversales | Administración | Los parámetros económicos se rigen por la fila de cuotas. El trabajo diario con admisiones se rige por la matriz de censo. |
| Consultar auditoría general y exportarla | Administración con la facultad correspondiente | Grupo propio. Lectura y exportación se comprueban por separado. Los eventos identifican actor, recurso, acción y resultado y omiten credenciales, DNI y contenido sanitario. [Política de auditoría](politica-auditoria-funcional.md) |
| Consultar el historial de un trámite o una ficha | Quien puede gestionar ese recurso | La vista se limita a las acciones relevantes para el expediente y a los campos autorizados. |
| Ver el estado de un correo y reintentar un envío fallido | Administración. Secretaría para sus invitaciones si se concede la acción específica | Operación sobre el mensaje del grupo y su finalidad. Reintentar un envío ya confirmado conserva la idempotencia. |
| Gestionar organizaciones y diagnóstico de plataforma | SuperAdmin y operación técnica habilitada | Auditoría técnica y acceso limitado al ámbito de la tarea. Las restauraciones y las exportaciones integrales se tramitan como operaciones específicas. Una exportación parcial de módulo conserva sus propios permisos. |

## Reglas para combinar y ampliar permisos

1. **Una persona puede tener varios roles.** Cada acción debe estar permitida por al menos una concesión completa sobre el mismo recurso. Una autorización de Familia para un educando y otra de Scouter para una rama no se combinan para ampliar la sección o el tipo de dato visible.
2. **El alcance lo determina el recurso.** Una asignación de rama, una tutela y la responsabilidad sobre una actividad son vínculos distintos. En documentos se comprueba también la relación con la inscripción, el pago o el expediente que da derecho al archivo.
3. **La pérdida de un rol afecta a ese rol.** Retirar Scouter y su asignación conserva las tutelas vigentes. Desactivar la cuenta suspende el acceso de todos sus roles. En ambos casos, la siguiente operación aplica el estado vigente en servidor, también desde un circuito Blazor abierto.
4. **Los cambios con historia siguen las reglas del módulo.** Una baja cierra una pertenencia. Una corrección de un documento firmado o justificante guarda una versión nueva con su huella y conserva el original. Los borrados definitivos siguen un procedimiento de conservación y supresión.
5. **Cada catálogo de capacidades fija quién la puede conceder, el alcance permitido y cuándo caduca.** Los roles base se mantienen en la plataforma durante el piloto. Para un perfil nuevo se documentan sus acciones, su ámbito, quién lo concede y dos pruebas de acceso, una permitida y otra denegada. Un módulo nuevo nace con acceso explícito por operación.
6. **Las operaciones privilegiadas son trazables.** Registrar concesiones, revocaciones y accesos sensibles desde la primera entrega. La autenticación reforzada de Administración y Coordinación sigue RNF01. La protección del último Admin se aplica en la misma transacción que la modificación de cuentas y roles. [Catálogo de requisitos](../requisitos/catalogo-requisitos.md)

## Decisiones que debe cerrar el piloto

Las alternativas y los casos que se llevarán al equipo directivo para DC12–DC15 están en las [propuestas de fase 1](../planificacion/decisiones-y-riesgos.md#propuestas-de-fase-1-para-el-equipo-directivo).

| Decisión | Propuesta de partida | Trabajo relacionado |
| --- | --- | --- |
| Profundidad del modelo | Roles base y un conjunto acotado de capacidades delegables. Evaluar roles personalizados cuando varios grupos necesiten combinaciones que no puedan expresar así. | [Base de identidad, #8](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/8) |
| Incorporar Tesorería y validar pagos | Incorporar Tesorería como rol propio. Empezar con Tesorería y Admin para validar pagos. Acordar si el Kraal necesita validar pagos de actividades de su rama y con qué límites. | [Peticiones del equipo directivo, #70](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/70) · [#76](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/76) |
| Lectura sanitaria e impresión | Confirmar los campos mínimos del resumen por rama, quién puede imprimirlo y cómo se concede el acceso temporal al dossier de una actividad. | [#73](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/73) |
| Alcance del coordinador de sección | Mantener una rama vigente durante el piloto. Ratificar si puede tramitar bajas en su rama o si las comunica a Secretaría, y si otras personas pueden recibir facultades de revisión. | [#74](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/74) |
| Acceso del educando mayor de edad | Definir el mecanismo de vinculación al expediente propio y revisar por separado las tutelas, el historial y las futuras autorizaciones al alcanzar la mayoría de edad. | [RF02](../requisitos/catalogo-requisitos.md) |
| Otros perfiles | Empezar con facultades concretas para Comunicaciones, material o apoyo a una actividad. Registrar los cargos de junta y asignar los accesos por separado. | [#68](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/68) · [#71](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/71) |

## Preguntas para contrastar la matriz

Las propuestas de partida sirven para comparar alternativas con el equipo directivo. Para cada respuesta, anotar quién realiza la tarea, quién puede sustituirle, qué datos necesita, en qué ámbito y qué excepción debe contemplarse. Un caso representativo con datos sintéticos ayuda a comprobar el acuerdo y a convertirlo después en un criterio de aceptación.

### Decisiones prioritarias

1. **¿Qué debe poder hacer Administración que hoy también puede hacer Coordinación?** Contrastar quién gestiona cuentas, roles, ajustes y auditoría general y quién toma decisiones del Kraal. Se propone que Administración sea responsable de las primeras tareas y pueda intervenir en los módulos mediante sus operaciones habituales. Coordinación dirige el trabajo educativo y las asignaciones de sección.
2. **¿Quién puede nombrar o sustituir a otro administrador?** Revisar cómo se hace el relevo y qué pasaría si se pierde el acceso a la única cuenta administradora. Se propone que un Admin habilite al sucesor mediante una operación auditada, que se proteja la última cuenta administradora activa y que la recuperación excepcional corresponda al ámbito federativo.
3. **¿Qué decisiones puede tomar un coordinador de sección por su cuenta?** Acordar si puede asignar scouters, aceptar admisiones, corregir fichas y tramitar bajas. Se propone que asigne scouters ya habilitados, gestione admisiones y corrija datos operativos dentro de su rama y comunique las bajas a Secretaría para cerrar la pertenencia.
4. **¿Quién puede validar o revertir un pago de actividad?** Acordar por separado quién revisa la inscripción, consulta el estado del pago, abre el justificante y valida o revierte el cobro. Se propone empezar con Tesorería y Administración para validar. Confirmar si al Kraal le basta consultar el estado o si necesita validar pagos de su propia rama.
5. **¿Qué información económica necesita Secretaría?** Revisar qué gestiones hace hoy y qué cambiaría con Tesorería. Se propone que Secretaría consulte el estado de la cuota y los pendientes del censo, y que Tesorería gestione importes, justificantes, rectificaciones y libro de cobros.
6. **¿Quién consulta o imprime datos sanitarios y durante cuánto tiempo?** Tomar como caso un campamento con varias ramas. Acordar qué campos necesita cada responsable, quién puede llevar una copia impresa y hasta cuándo dura el acceso. Se propone autorizar por separado las alertas de rama, el dossier de actividad y la ficha médica completa.
7. **¿Qué puede hacer cada tutor cuando hay varias tutelas?** Acordar quién puede ver y actualizar la ficha, autorizar actividades y consultar una inscripción o justificante aportado por otro tutor. Se propone decidir el acceso por tutela y por trámite. Contrastar el caso de dos tutores con acceso al portal y solo uno autorizado para inscribir.
8. **¿Qué sucede cuando alguien deja una función y sigue vinculado al grupo?** Revisar el caso de una scouter que deja el Kraal y sigue siendo madre, y el de un tesorero que deja el cargo y sigue siendo socio. Se propone que la retirada del rol y de sus asignaciones surta efecto en la siguiente operación, conservando las demás responsabilidades y el historial.

### Decisiones para las siguientes entregas

9. **¿Cómo se gestiona el acceso al alcanzar la mayoría de edad?** Acordar cuándo obtiene el educando acceso a su expediente, quién verifica la vinculación y qué acceso conservan los tutores a trámites anteriores. Se propone vincular la cuenta al expediente de forma explícita y revisar las tutelas al hacer el cambio.
10. **¿Qué cobertura temporal necesita el grupo?** Confirmar si una persona debe poder coordinar dos ramas o cubrir una actividad de otra rama, quién concede ese acceso y cuándo termina. Se propone mantener una rama habitual y conceder un permiso temporal para las excepciones identificadas.
11. **¿Qué responsabilidades justifican un rol nuevo?** Contrastar si Comunicaciones, Material o alguno de los cargos de Junta necesita un conjunto estable de permisos. Se propone empezar por facultades concretas, como publicar noticias o gestionar pedidos de una rama, y registrar por separado los cargos y su vigencia.
12. **¿Qué correcciones, archivados y exportaciones requieren una aprobación expresa?** Contrastar tres casos concretos: corregir un DNI, corregir un justificante y exportar el libro de socios. Se propone permitir la corrección dentro del flujo del módulo, conservar el original del justificante mediante versionado y comprobar y registrar el permiso para exportar.

## Diferencias que habrá que aplicar al código

### Base de integración

La revisión estática del 26/11/2026 toma como candidato el árbol de trabajo de `feature/historial-pertenencia-56`. Su `HEAD` y `develop` apuntaban a `d73eb14`. Censo y Secretaría, importación ASDE, pertenencia e invitación de tutores y la matriz estaban en cambios locales pendientes de confirmar.

La rama local de [#71 · Pedidos por sección](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/71) contiene `ca94317` y su propia migración, `Paso16RamaPedidosMaterial`. Incluye pruebas de listado, cambio de estado y CSV por ámbito. La issue sigue abierta. La comprobación de descargas de comprobantes queda pendiente para la integración.

Las dos líneas cambian `WebScoutDbContext`, el snapshot y el servicio de pedidos. Sus migraciones tienen identificadores distintos. El riesgo es conciliar cambios del modelo y conservar una línea compatible con los entornos donde ya se hayan aplicado migraciones. Antes de integrar, comprobar el historial aplicado, reconciliar el modelo y validar en PostgreSQL tanto una instalación desde cero como la actualización de una base con datos sintéticos. Regenerar únicamente las migraciones que aún no se hayan aplicado. [Política de migraciones](migraciones-ef-core.md)

### Correcciones que pueden prepararse sin esperar a la matriz definitiva

| Área | Evidencia en el código revisado | Corrección y verificación |
| --- | --- | --- |
| Mutaciones de actividades | La página exige `AreaKraal`. El servicio crea, edita y cambia estados sin comprobar la capacidad del actor, la autoría ni la rama. La actualización general acepta `Estado` y `RamasDestinatarias`. El borrado restringe el estado a borrador o cancelada. [Página](../../src/WebScout.Web/Features/Activities/Pages/KraalActivities.razor) · [Servicio](../../src/WebScout.Web/Features/Activities/Services/ServicioActividades.cs) | Autorizar cada mutación en servidor y comprobar el alcance anterior y el solicitado. Probar que un Scouter autorizado edita un borrador propio de su rama y que se deniega una publicación, un borrador ajeno o un cambio a otra rama fuera de su permiso. |
| Versionado de justificantes y comprobantes | La subida de justificantes de inscripción intenta borrar el archivo anterior antes de guardar el nuevo. En pedidos se escribe un archivo con nombre nuevo y se sustituye su referencia, sin registrar versiones ni huellas. [Inscripciones](../../src/WebScout.Web/Features/Inscriptions/Services/ServicioInscripciones.cs) · [Pedidos](../../src/WebScout.Web/Features/Orders/Services/ServicioPedidosMaterial.cs) | Conservar los originales y registrar cada sustitución con SHA-256. Probar que una subida fallida deja la versión vigente disponible, que el justificante compartido conserva sus referencias y que cada descarga histórica exige permiso sobre el recurso. |
| Revocación durante una sesión | `IServicioAlcanceSeccion` consulta cuenta activa, roles y asignación vigentes. Varias páginas de gestión abren con los roles de la sesión y sus operaciones todavía no usan esa comprobación. La cookie se configura con 14 días y renovación deslizante. Ese valor corresponde a su caducidad. [Alcance vigente](../../src/WebScout.Web/Features/Identity/Services/ServicioAlcanceSeccion.cs) · [Configuración de identidad](../../src/WebScout.Web/Features/Identity/IdentityServiceExtensions.cs) | Reutilizar la lectura de cuenta y roles vigentes en las operaciones privadas pendientes, conservando los controles por recurso. Probar la revocación o desactivación en una sesión HTTP y en un circuito Blazor ya abiertos. |
| Auditoría sanitaria | La exportación CSV del dossier registra auditoría funcional. La consulta del dossier en pantalla genera una traza de aplicación, y la consulta de datos sanitarios en el censo carece de evento funcional en el flujo revisado. [CSV](../../src/WebScout.Web/Features/Dossier/Endpoints/DossierEndpoints.cs) · [Dossier](../../src/WebScout.Web/Features/Dossier/Services/ServicioDossierAsistencia.cs) · [Censo del Kraal](../../src/WebScout.Web/Features/Participants/Pages/CensoEducandosKraal.razor) | Registrar lecturas sanitarias autorizadas con actor, recurso, ámbito y resultado. Probar que la auditoría omite los datos de salud y que una lectura denegada carece de evento de éxito. |
| Autenticación reforzada | El inicio de sesión revisado usa contraseña, con mínimo configurado de seis caracteres y `lockoutOnFailure: false`. RNF01 exige MFA para Administración y Coordinación. [Configuración](../../src/WebScout.Web/Features/Identity/IdentityServiceExtensions.cs) · [Login](../../src/WebScout.Web/Features/Identity/IdentityEndpoints.cs) · [RNF01](../requisitos/catalogo-requisitos.md) | Preparar MFA, recuperación y control de intentos fallidos como entrega propia antes de habilitar la nueva gestión de accesos privilegiados. |

### Aplicación de las decisiones del equipo directivo

| Decisión pendiente | Situación actual y propuesta a contrastar |
| --- | --- |
| [DC12 · Facultades de Administración y Coordinación](../planificacion/decisiones-y-riesgos.md#registro-de-decisiones) | Comparten las entradas de Ajustes y Supervisión. El nombramiento de Secretaría exige alcance global, y el mismo alcance administrativo incluye tutelas, ASDE e invitaciones de tutores. Aprobar qué se asigna a cada rol por acción. Comprobar antes que cada grupo activo tenga Administración habilitada. [Roles](../../src/WebScout.Web/Features/Identity/Domain/RolesScout.cs) · [Censo](../../src/WebScout.Web/Features/Participants/Censo/ServicioCensoSecretaria.cs) · [Importación](../../src/WebScout.Web/Features/Participants/ImportarAsde/ServicioImportacionAsde.cs) · [Invitaciones](../../src/WebScout.Web/Features/Participants/Tutores/ServicioInvitacionTutor.cs) |
| [DC13 · Facultades del coordinador de sección](../planificacion/decisiones-y-riesgos.md#registro-de-decisiones) | El coordinador puede editar DNI, tramitar bajas y reactivar dentro de su rama. Contrastar el flujo de comunicación a Secretaría de la matriz con la alternativa del segundo análisis: conservar las bajas y reactivaciones ya implementadas en la rama y reservar la edición de DNI a los roles acordados. [Gestión de sección](../../src/WebScout.Web/Features/Participants/Services/ServicioGestionSeccion.cs) |
| [DC14 · Inscripciones y pagos](../planificacion/decisiones-y-riesgos.md#registro-de-decisiones) | `RevisarInscripcionAsync` cambia el estado de la inscripción con permiso de lectura de la rama. La descarga del justificante es un endpoint separado con una comprobación de alcance equivalente para el Kraal. Conviene distinguir revisión de inscripción de validación de pago. La asignación de la segunda acción queda pendiente. [Inscripciones](../../src/WebScout.Web/Features/Inscriptions/Services/ServicioInscripciones.cs) · [Descarga](../../src/WebScout.Web/Features/Inscriptions/Endpoints/JustificanteEndpoints.cs) · [#70 · propuesta de validación por Kraal y Tesorería](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/70) |
| [DC15 · Acceso sanitario](../planificacion/decisiones-y-riesgos.md#registro-de-decisiones) | El censo del Kraal carga fichas médicas para mostrar alertas y contactos. El dossier limita participantes por rama, pero la lectura se basa en el alcance Kraal, sin asignación sanitaria a la actividad ni permiso específico de impresión. El resolvedor incluye SuperAdmin en el alcance global. Las páginas del Kraal y el CSV tienen listas de entrada propias. Propuesta a validar: permisos separados para alertas de rama, dossier de actividad y ficha completa. [Censo](../../src/WebScout.Web/Features/Participants/Services/ServicioEducandos.cs) · [Dossier](../../src/WebScout.Web/Features/Dossier/Services/ServicioDossierAsistencia.cs) · [Alcance](../../src/WebScout.Web/Features/Identity/Services/ServicioAlcanceSeccion.cs) · [#73](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/73) |

### Funciones pendientes de entrega

- Directorio y ciclo de vida general de cuentas, incluida la recuperación. Ya hay invitaciones vinculadas a una tutela y concesión de Secretaría desde el censo. La gestión general de roles, la transferencia de Administración, la protección del último Admin y la habilitación del primero quedan por implementar. [#8](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/8)
- Pantallas de asignación y revocación de scouters y coordinadores para el modelo de asignaciones existente. [#74](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/74)
- Tesorería, concesiones delegadas y perfil del educando mayor de edad, conforme a las decisiones de alcance recogidas en esta matriz. [#76](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/76) · [RF02 y RF04](../requisitos/catalogo-requisitos.md)

### Orden de trabajo propuesto

1. Delimitar y confirmar por separado la base del censo y las mejoras de documentación. Integrar pedidos con su comprobación de migraciones.
2. Resolver DC12–DC15 con el equipo directivo. Preparar en paralelo entregas independientes de autorización de actividades, versionado de archivos, revocación de sesiones, auditoría sanitaria y MFA. Cada entrega tiene pruebas propias y puede revisarse por separado.
3. Aplicar las capacidades por acción con las decisiones acordadas. Priorizar las asignaciones de sección y coordinar la entrega de las nuevas funciones de cuentas y roles con la protección de la última cuenta administradora. Incorporar Tesorería a partir de los acuerdos sobre pagos.

## Verificación de cada entrega

Validar con PostgreSQL real, dos grupos y datos sintéticos. Comprobar las acciones en servidor además de su visibilidad en pantalla. Las pruebas deben incluir las descargas, las exportaciones y los efectos de la revocación cuando corresponda.

En la revisión estática se localizaron pruebas de revocación de Secretaría y de asignación de sección, aislamiento del dossier entre grupos y ramas, conservación de periodos y subsanación de un justificante compartido. Los escenarios completos de la tabla requieren comprobar las nuevas rutas, sus permisos y sus efectos tras integrar cada entrega. [Censo](../../tests/WebScout.IntegrationTests/CensoSecretariaTests.cs) · [Secciones](../../tests/WebScout.IntegrationTests/AlcanceSeccionTests.cs) · [Dossier](../../tests/WebScout.IntegrationTests/DossierAttendanceServiceTests.cs) · [Justificantes](../../tests/WebScout.IntegrationTests/InscriptionServiceTests.cs)

| Escenario | Resultado esperado |
| --- | --- |
| Una persona es tutora y Scouter en Manada | Accede a sus educandos por tutela y al Kraal de Manada por asignación. Al retirar Scouter pierde la operación del Kraal en el siguiente intento y conserva el acceso familiar. |
| Un responsable pasa de Manada a Tropa durante su sesión | Recupera el alcance que le corresponde en Tropa y las acciones de Manada quedan denegadas. La prueba incluye un comprobante y un CSV. |
| Secretaría consulta una ficha administrativa y un dossier sanitario | Puede consultar el censo de su grupo. El dossier queda denegado si carece de una concesión sanitaria aplicable. |
| Tesorería revisa un justificante autorizado | Puede descargar y validar el justificante de su grupo. La ficha clínica y los justificantes de otro grupo quedan denegados. |
| Dos administradores intentan retirar al otro de forma concurrente | La operación mantiene al menos un Admin activo y deja trazabilidad del resultado. |
| Se corrige un justificante versionado | Se conserva el original y se registra una nueva versión con su huella. El enlace previo sigue sujeto al permiso de su recurso. |
| Un Admin consulta la auditoría | Recibe únicamente los eventos autorizados de su grupo. Los eventos excluyen datos clínicos, credenciales y números de documento. |
