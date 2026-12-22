# Estudio de mercado de plataformas de gestión para asociaciones juveniles y grupos scout

**WebScout SCLM · 26–27 de noviembre de 2026 · Issue [#84](https://github.com/PablodeHaroCorredor/webscout-sclm/issues/84)**

## 1. Conclusiones para el producto

WebScout SCLM parte de un piloto con Lestonnac 330 y aspira a servir a varios grupos de Scouts de Castilla-La Mancha. La oferta comparable se divide en herramientas scout centradas en secciones y progresión educativa, plataformas de campamentos centradas en inscripciones y trabajo de campo, y CRM o ERP centrados en socios, cobros y comunicación. Ninguna de las soluciones revisadas demuestra por su documentación pública, por sí sola, el recorrido completo definido para el piloto: censo familiar persistente, ficha sanitaria anual, inscripción individual de hermanos con un justificante compartido, revisión acotada por sección y salidas de cocina y botiquín. Una demostración con los mismos casos de uso permitiría verificar el alcance de cada producto.

El referente local más importante es el **CRM de ASDE**. Su [carta de servicios](https://scout.es/carta-de-servicios/) lo incluye y una [guía pública de 2021](https://www.scout.es/wp-content/uploads/2021/06/Guia-CRM-para-Organizacion-Federada.pdf) documenta CiviCRM para el censo; la configuración actual debe confirmarse con la federación. WebScout debe convivir con ese registro y reducir la doble captura de datos. La ventaja que merece comprobar con usuarios es la coordinación de **familias, responsables de sección y secretaría** durante toda la ronda y cada campamento, con acceso restringido a los datos de menores. [Visión del piloto](definicion-mvp-piloto.md).

La prioridad de producto es completar y medir ese recorrido antes de ampliar el ERP con contabilidad, tienda avanzada o insignias. Las mejores oportunidades posteriores son un modo de consulta segura durante actividades con poca cobertura, seguimiento de consentimientos de imagen por foto, vencimientos de documentación del voluntariado e interoperabilidad verificable con ASDE. Son **hipótesis de evolución**, no decisiones de alcance aprobadas.

Para el análisis funcional y estructural detallado se ha elegido **ClubHelix** por su modelo familiar, sus flujos juveniles y su estructura de organizaciones. Se recorrieron su demo pública y una organización propia, primero en Free y después en un trial Standard activado por el propietario el 27 de noviembre. Los hallazgos, límites y protocolo de prueba están en el [análisis de ClubHelix](analisis-funcional-estructural-clubhelix.md). La inspección confirma su utilidad como referente funcional y el exceso de complejidad de su editor web para el objetivo de WebScout.

## 2. Alcance y método

Se revisaron páginas comerciales, ayuda y documentación publicadas por los propios proveedores y fuentes institucionales, consultadas el **26 de noviembre de 2026**. Se incluyeron productos de España y del extranjero por similitud funcional, aunque algunas licencias y programas pedagógicos solo sirven a sus organizaciones de origen. «Estructura» significa aquí **organización de usuarios, datos y módulos que el proveedor describe públicamente**; no se infiere su arquitectura interna. Los precios son precios anunciados, no presupuestos comparables: cambian la moneda, los impuestos, la unidad de cobro, las comisiones y los servicios incluidos. La revisión de ClubHelix se amplió el **27 de noviembre** a una organización propia con trial Standard, un dependiente ficticio, dos pedidos familiares gratuitos de dos entradas cada uno, un tipo de membresía sintético oculto y un miembro juvenil de alta manual, también sintético. El formulario volvió a borrador al terminar; el [análisis detallado](analisis-funcional-estructural-clubhelix.md) describe el resultado de cada prueba. No se ejecutaron recorridos con pago positivo, pruebas de permisos entre organizaciones ni auditorías de seguridad.

El alcance de WebScout usado para contrastar procede de la [definición del MVP](definicion-mvp-piloto.md), el [mapa funcional](../architecture/mapa-funcional-scout.md), la [visión multigrupo](../evolucion/vision-multigrupo.md) y el [estado del proyecto](../estado-proyecto.md). Se distingue la necesidad de producto de su grado de implementación; este estudio no certifica que una función esté terminada.

## 3. Mercado accesible y compradores

Scouts de Castilla-La Mancha publica **15 grupos** en 10 municipios y habla de **casi 2.000 scouts**: es la población de referencia para un despliegue regional, no una cifra de clientes interesados. ASDE declara **309 grupos y 35.000 personas asociadas**, con datos a enero de 2026; esta segunda cifra acota una posible extensión federativa, pero no equivale a un mercado ya disponible para WebScout. [SCLM: crecimiento](https://scoutsclm.org/mundo-scout/crecimiento/) · [SCLM: portada](https://scoutsclm.org/) · [ASDE: carta de servicios 2026](https://scout.es/wp-content/uploads/2026/02/Carta-de-Servicios-Definitiva_Baja.pdf).

| Actor | Compra o influye | Trabajo que necesita resolver |
| --- | --- | --- |
| Grupo scout y secretaría | Decisor operativo y posible pagador | Censo, altas y bajas, permisos, documentos, cuotas y relación con ASDE. |
| Coordinación y scouters de sección | Usuarios que determinan la adopción | Convocatorias, asistencia, autorizaciones, alergias, contactos de emergencia y comunicación acotada. |
| Familias y tutores | Usuarios finales | Una cuenta para varios educandos, datos actualizados, trámites sencillos y evidencia de lo entregado. |
| Federación regional | Posible patrocinador, implantador o comprador colectivo | Escalar a grupos autónomos sin acceso indiscriminado a expedientes; soporte y datos federativos proporcionales. |

La compra **por grupo**, **por sección**, **por usuario administrador** y **por inscripción anual** aparece en los productos revisados. Para SCLM conviene validar quién asume alojamiento, formación y soporte antes de fijar una tarifa. Los 15 grupos no son una previsión de ventas.

## 4. Soluciones comparables y su estructura

### 4.1. Herramientas scout y federativas

| Solución | Estructura y capacidades públicas más relevantes | Precio o disponibilidad publicada | Lectura para WebScout |
| --- | --- | --- | --- |
| [CRM de ASDE](https://scout.es/carta-de-servicios/) | Federación → organización federada → grupo → contactos y membresías. Su [guía pública de 2021](https://www.scout.es/wp-content/uploads/2021/06/Guia-CRM-para-Organizacion-Federada.pdf) documenta responsables con búsquedas, informes y CiviCRM como interfaz. | Servicio federativo; no se presenta como SaaS para contratar. | Sistema de referencia para pertenencia y número ASDE. Confirmar campos y flujos actuales, e integrar o conciliar sin duplicar el censo nacional. |
| [Online Scout Manager](https://www.onlinescoutmanager.co.uk/features/overview.html) (Reino Unido) | Grupo → secciones → miembros, líderes y padres. Insignias, programa, eventos, asistencia, lista de espera, comunicación, [portal de familias con datos dietéticos y alergias](https://www.onlinescoutmanager.co.uk/features/parents.html) y pagos. | [Bronze gratis; Silver £18 y Gold £24 por sección/año](https://www.onlinescoutmanager.co.uk/plans.html), con extras. Fuera del Reino Unido hay [condiciones fiscales específicas](https://www.onlinescoutmanager.co.uk/terms-of-use.html). | Competidor funcional amplio para la gestión cotidiana. Interesa su modularidad por sección y el portal de familias. |
| [TroopWebHost](https://www.troopwebhost.com/details.htm) (EE. UU.) | Tropa → scouts, progenitores y responsables; web pública y privada, calendario, inscripción y permiso electrónico, progresión, comunicación, fotos, inventario y cuentas económicas. | [US$109 por tropa/año](https://www.troopwebhost.com/order.htm); dominio propio y almacenamiento adicional aparte. | Referencia de suite integral y de permisos por rol, con reglas y terminología ligadas a Scouting America. |
| [ScoutsTracker](https://scoutstracker.ca/sc/info/?tab=pricing) (Canadá y otros programas) | Consejo/área → grupo → sección → jóvenes y familias. Insignias y eventos; los calendarios se propagan entre niveles; documenta formularios y aprobaciones electrónicas. | Su página indica gratuidad para miembros de Scouts Canada; muestra también licencias por sección para otros programas. | Aprender de la coordinación multinivel y de la progresión. Su gratuidad canadiense no sirve como precio para España. |
| [Scoutbook Plus](https://help.scoutbook.scouting.org/knowledge-base/getting-a-unit-started-in-scoutbook/) (EE. UU.) | Organización oficial → unidad → patrulla o sección → scout y progenitor. Registro oficial de progresión, calendario, asistencia y permisos por posición. | [Gratuito para unidades de Scouting America](https://help.scoutbook.scouting.org/faq/). | Benchmark de registro pedagógico federado; no sustituye al CRM de ASDE. |
| [ClubHelix para scouts y grupos juveniles](https://clubhelix.com/es/soluciones/scouts-y-grupos-juveniles) | Su oferta pública presenta organización → secciones → cuenta adulta y menores vinculados, con reuniones, campamentos, salud, consentimientos, comunicación y web. En el trial, el alta manual de un menor, el dependiente familiar y la entrada de inscripción quedaron como recorridos distintos; «Teams» se orienta a competición. | Plan Free hasta cinco miembros y trial Standard de 14 días con tarjeta, ya activado por el propietario en su organización. El panel presenta precios en EUR para Europa occidental; siguen por aclarar las condiciones contractuales y de datos de una entidad española. | [Demo y trial Standard analizados](analisis-funcional-estructural-clubhelix.md). Los módulos «Programs» y «Check-in» figuran como Pro; confirmar su coste y el recorrido scout completo antes de evaluarlo como alternativa de compra. |

Como señal de mercado adicional, [ScoutOS](https://scoutos.com.ar/) anuncia desde Argentina padrón, salidas, progresión, finanzas, inventario y permisos, con [precio por tramo de beneficiarios activos](https://scoutos.com.ar/precios). Se registra como observación de oferta scout específica; no se ha comprobado su uso en España.

### 4.2. Campamentos, asociaciones y ERP general

| Solución | Estructura y capacidades públicas más relevantes | Precio o disponibilidad publicada | Lectura para WebScout |
| --- | --- | --- | --- |
| [Nikaua](https://nikaua.com/producto/gestion/) (España) | Organización → temporada/campamento → turno → grupo → participante y familia. Tres aplicaciones para coordinación, monitores y familias; documentación, salud, incidencias, fotos, cobros y trabajo sin conexión. | [Esencial 39 €/mes con pago anual hasta 300 inscripciones; Pro 89 €/mes hasta 1.000](https://nikaua.com/precios/), sin IVA; alta y exceso de inscripciones según tarifa. | Referente fuerte para el día de campamento, la vista de emergencia y la ausencia de cobertura; su unidad comercial es la inscripción anual. |
| [SIMUN](https://www.simun.es/) (España) | Entidad → familias, participantes y trabajadores → actividades. Inscripción, consentimiento, cobros, facturación, asistencia, intranet por rol e informes. | [Demo de 1 usuario y 100 contactos a 0 €; Profesional 15 €/usuario/mes](https://www.simun.es/caracteristicas-y-precios), sin IVA, con límites y extras. | Alternativa horizontal para ocio y asociaciones; verificar en demo los permisos por sección y la gestión sanitaria. |
| [Berrly](https://www.berrly.com/es/planes-y-precios/) (España) | Sede/entidad → socios → cuotas, comunicaciones y zona privada; en planes superiores, eventos, documentos y API. Su [FAQ indica licencia por sede](https://www.berrly.com/es/faqs). | [Standard 35 €/mes y Advanced 75 €/mes en modalidad anual](https://www.berrly.com/es/planes-y-precios/), sin IVA; comisiones de cobro y app aparte. | Referente de socios y tesorería; el coste por sede importa si se escala a 15 grupos. |
| [AssoConnect](https://www.assoconnect.com/fonctionnalites/adhesions) (Francia) | Asociación → miembros y grupos → adhesiones, cuotas, donativos, eventos, web y contabilidad enlazada. | Oferta de cobro gratuita y planes superiores anunciados; precio final según plan y contratación. | Referente de integración administrativa para asociaciones, con localización francesa a revisar. |
| [CiviCRM](https://docs.civicrm.org/user/en/latest/introduction/what-is-civicrm/) (código abierto) | Contactos individuales, hogares y organizaciones, relaciones y componentes activables: membresía, eventos, contribuciones, correo, casos e informes. Puede integrarse con un CMS. | Sin licencia de software por usuario; alojamiento, implantación, extensiones y soporte requieren presupuesto propio. | Opción de adaptar una plataforma existente y base del CRM de ASDE; habría que comprobar el coste de construir el flujo scout específico. |
| [Odoo 19](https://www.odoo.com/documentation/19.0/applications/sales/crm/optimize/member_partner_module.html) (ERP general) | Contactos y aplicaciones de CRM, membresía, eventos, ventas, web y contabilidad. En Odoo 19, el módulo Membresía/Asociación sustituye la aplicación anterior. | [Una aplicación gratuita; planes de todas las aplicaciones por usuario interno](https://www.odoo.com/es_ES/pricing). Implantación y personalización pueden tener coste separado. | Opción de ERP configurable; el flujo de tutela, salud y autorización por menor exigiría evaluación y posiblemente desarrollo. |

Las capacidades de las tablas son **declaraciones y documentación del proveedor**, no resultados de una prueba independiente. La ausencia de una función en la tabla significa que no fue decisiva para esta comparación, no que el producto no la incluya.

## 5. Patrones útiles de diseño y operación

1. **Estructura por niveles.** OSM cobra y administra por sección; ScoutsTracker permite coordinar calendarios desde niveles superiores; ASDE organiza su censo por federación, organización y grupo. La visión multigrupo de WebScout debe preservar la autonomía del grupo, las asignaciones de sección y un soporte federativo delegado y auditado. [OSM: compromiso y secciones](https://www.onlinescoutmanager.co.uk/commitment.html) · [ScoutsTracker: estructura](https://scoutstracker.ca/sc/info/?tab=pricing) · [Visión SCLM](../evolucion/vision-multigrupo.md).
2. **Una cuenta familiar, expedientes individuales.** TroopWebHost vincula progenitores y scouts; ClubHelix y Nikaua presentan superficies distintas para familia y equipo. En WebScout la autorización, salud y estado de cada educando deben permanecer separados aunque compartan tutor o transferencia. [TroopWebHost: miembros](https://www.troopwebhost.com/details.htm) · [ClubHelix: familias](https://clubhelix.com/es/soluciones/scouts-y-grupos-juveniles) · [MVP](definicion-mvp-piloto.md).
3. **Trabajo durante la actividad.** Nikaua y TroopWebHost ofrecen funciones móviles sin conexión. Para WebScout importa la disponibilidad real de asistencia y teléfonos de emergencia, junto con caducidad del acceso local, revocación y registro posterior de acciones. La solución concreta debe probarse con teléfonos y cobertura del piloto. [Nikaua: app de monitores](https://nikaua.com/producto/monitores/) · [TroopWebHost: móvil](https://www.troopwebhost.com/details.htm).
4. **Módulos con límites claros.** CiviCRM activa componentes según necesidad; OSM separa plan base y extras; Berrly separa eventos del plan inicial. Este patrón permite empezar por la operación scout y ampliar después la gestión recurrente de cuotas, inventario o progresión si los grupos demuestran que la necesitan. [CiviCRM: componentes](https://docs.civicrm.org/user/en/latest/introduction/components/) · [OSM: planes](https://www.onlinescoutmanager.co.uk/plans.html) · [Berrly: planes](https://www.berrly.com/es/planes-y-precios/).
5. **El precio depende del uso real.** Un grupo con cinco secciones, varios administradores y muchas actividades paga unidades distintas según proveedor. Hay que comparar coste anual total de alojamiento, soporte, almacenamiento, correo, pagos, formación y salida de datos, no solo la cuota inicial.

## 6. Encaje con el alcance de WebScout y prioridades propuestas

| Necesidad | Situación en la definición de WebScout | Acción de producto sugerida |
| --- | --- | --- |
| Familia, educandos, salud anual, actividad e inscripción por menor | Núcleo del [MVP](definicion-mvp-piloto.md). | Mantener como recorrido de aceptación y medir tiempo y errores con familias y scouters. No tratarlo como ventaja exclusiva sin una prueba comparativa. |
| Revisión por sección, permisos y descargas privadas | Reglas del [mapa funcional](../architecture/mapa-funcional-scout.md) y de [seguridad](../architecture/politica-seguridad-y-permisos.md). | Probar casos negativos entre secciones y grupos, incluyendo CSV, documentos y acceso revocado. |
| Censo federativo y ronda anual | El [CRM de ASDE](https://www.scout.es/wp-content/uploads/2021/06/Guia-CRM-para-Organizacion-Federada.pdf) ya mantiene contactos y membresías federativas. | Formalizar campos propietarios, identificadores, altas, bajas, conflictos y exportación/conciliación; acordarlo con ASDE/SCLM antes de sincronizar automáticamente. |
| Consulta de emergencia sin cobertura | Nikaua, OSM y TroopWebHost documentan acceso móvil sin conexión. | Validar necesidad en campamento; diseñar un conjunto mínimo, cifrado, con expiración y borrado tras revocación. Prioridad posterior al recorrido online seguro. |
| Fotografías y cesión de imagen | La [biblioteca de fotos](../architecture/mapa-funcional-scout.md) aparece en el alcance ampliado. | Exigir comprobación de audiencia y consentimiento por participante y destino antes de publicar; probar retirada y versiones. |
| Voluntariado | Nikaua y ClubHelix publican seguimiento de certificados y formación. | Entrevistar a coordinación sobre vencimientos, titulaciones y permisos; incorporar si evita una carga manual relevante. |
| Progresión e insignias | Diferenciador visible de OSM, ScoutsTracker y Scoutbook Plus; no pertenece al MVP actual. | Investigar demanda y propiedad del programa pedagógico SCLM antes de modelar insignias o contenidos. |
| Cuotas, contabilidad e inventario | El [MVP](definicion-mvp-piloto.md) sí contempla cuota de actividad y justificante bancario, pero excluye pasarela, contabilidad de doble partida e inventario. | Separar comprobación de cuotas de contabilidad formal. Priorizar conciliación sencilla solo si secretaría y tesorería la validan. |

### Construir o adaptar

| Ruta | A favor | Coste y condición para elegirla |
| --- | --- | --- |
| Continuar WebScout SCLM | Ajuste directo al piloto, vocabulario ASDE y control del flujo de menores y grupos. | Mantener producto, seguridad, soporte y portabilidad. Confirmar que los grupos adoptan el recorrido y que la federación puede sostenerlo. |
| Adaptar CiviCRM | Base existente de socios y eventos; conocimiento y datos ya presentes en ASDE. | Estimar la adaptación de salud, tutela, documentos versionados, permisos por recurso y vistas de campamento sobre una instalación concreta. |
| Contratar un SaaS scout o de campamentos | Menor tiempo de implantación si su flujo encaja. | Probar con casos reales sintéticos, disponibilidad en España, residencia y salida de datos, soporte, coste anual y compatibilidad con ASDE. |

## 7. Modelo económico y riesgos de adopción

Los precios observados ilustran modelos distintos: OSM publica **£18–24 por sección/año** en sus niveles de pago; TroopWebHost, **US$109 por tropa/año**; Nikaua, **39–89 €/mes** con pago anual y límite de inscripciones; Berrly, **35–75 €/mes** en modalidad anual para sus dos primeros planes; SIMUN, **15 €/usuario/mes** en Profesional. Cada cifra tiene alcance, impuestos y extras diferentes, detallados en los enlaces de la sección 4. No se usa ninguna como precio recomendado para WebScout.

Para mostrar la escala de un despliegue regional, **si los 15 grupos publicados por SCLM contrataran y pagaran durante 12 meses**, una cuota hipotética de 10, 30 o 50 €/grupo/mes produciría respectivamente **1.800, 5.400 o 9.000 € anuales brutos**. Es una operación aritmética, no una previsión: presupone adopción completa y excluye IVA, infraestructura, desarrollo, soporte, formación y morosidad. Sirve para preguntar si el sostenimiento debe recaer en cada grupo, en la federación o en financiación mixta.

Los mayores riesgos de adopción son la **doble captura con ASDE**, los cambios de responsables voluntarios cada ronda, el trabajo con poca cobertura, la formación de familias con distinto nivel digital y la confianza para tratar datos de menores. La información de salud es una categoría especial según la [AEPD](https://www.aepd.es/preguntas-frecuentes/2-tus-obligaciones-como-responsable-del-tratamiento/5-bases-legitimadoras-del-tratamiento/FAQ-0215-cuales-son-las-bases-de-legitimacion-para-el-tratamiento-de-las-categorias-especiales-de-datos); la [AEPD también distingue el tratamiento de asociaciones de familias y la difusión de imágenes](https://www.aepd.es/guias/guia-centros-educativos.pdf). Las bases jurídicas, plazos y roles de responsable y encargado se deben cerrar en la [política de privacidad del proyecto](../requisitos/privacidad-y-conservacion.md) antes del piloto con datos reales. Las afirmaciones de seguridad de los proveedores no sustituyen una evaluación contractual y técnica.

## 8. Validación pendiente antes de cambiar el backlog

Propuesta de entrevistas: **5 grupos de SCLM de distinto tamaño**, **2 personas de la federación**, **3 responsables de sección**, **3 de secretaría o tesorería** y **5 familias**. Son objetivos de investigación, no una muestra ya realizada. En cada sesión conviene observar tareas con datos sintéticos:

1. Alta o actualización de una familia con dos educandos de secciones distintas y una ficha sanitaria que cambia a mitad de ronda.
2. Inscripción de hermanos en un campamento con un solo justificante, subsanación de uno de ellos y revisión sin acceso cruzado entre secciones.
3. Preparación del dossier de asistencia, cocina y botiquín; comprobación de lo que se necesita sin cobertura y de quién puede verlo.
4. Conciliación de un CSV de ASDE con altas, bajas y duplicados; aclaración del dato que manda en cada sistema.
5. Publicación o retirada de fotos cuando un participante no tiene autorización de difusión.

Registrar para cada tarea **tiempo**, **errores o pasos manuales**, **documentos pendientes**, **dudas de permisos** y **solicitudes de soporte**. Preguntar quién pagaría, con qué presupuesto, qué datos migraría y qué haría que abandonase el sistema. Antes de decidir construir una función nueva, pedir a al menos dos proveedores candidatos una demostración de los mismos escenarios y un presupuesto anual completo. La prioridad se decide con esa evidencia y con el coste de mantener WebScout, no por el número de funciones anunciado en una página comercial.

## 9. Ficha para comparar demostraciones y presupuestos

Aplicar los mismos criterios a WebScout y a cada alternativa; dejar la casilla «sin verificar» cuando falte evidencia, en vez de asignar una puntuación por la publicidad del proveedor.

| Criterio | Evidencia que se debe pedir |
| --- | --- |
| Recorrido familiar y de campamento | Demostración completa de las cinco tareas de la sección 8 con datos sintéticos; tiempo y errores observados. |
| Aislamiento y permisos | Denegación entre grupos y secciones en pantallas, descargas, exportaciones y sesión revocada; auditoría de acceso a salud. |
| Relación con ASDE | Formatos de importación y salida, identificadores estables, resolución de duplicados, bajas e historial por ronda. |
| Privacidad y continuidad | Contrato de tratamiento, subencargados, localización de datos, copias, restauración, retención, reversibilidad y modo sin conexión si se ofrece. |
| Coste anual total | Presupuesto para uno y 15 grupos, con secciones, administradores, almacenamiento, correo, comisiones, implantación, formación y soporte incluidos. |
| Adopción | Prueba con responsables voluntarios y familias; esfuerzo de alta, aprendizaje, accesibilidad móvil y soporte necesario al cambiar de ronda. |

