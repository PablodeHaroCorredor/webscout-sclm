# Demostración temporal por enlace

Esta modalidad sirve una copia aislada de WebScout desde el ordenador del responsable. La persona invitada solo necesita un navegador. Cloudflare Quick Tunnel proporciona un enlace HTTPS temporal; el ordenador, Docker Desktop y la conexión a Internet deben permanecer activos durante la prueba.

## Preparación

1. Abrir Docker Desktop.
2. Desde la raíz de este repositorio, ejecutar:

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\iniciar-demo.ps1
~~~

El primer arranque descarga las imágenes y compila la aplicación. El script crea una configuración privada en .env.demo, inicia PostgreSQL, Mailpit y la web, comprueba el grupo piloto y después inicia el túnel. Copiar el enlace HTTPS que muestra al final. Para comprobar primero solo la web local, añadir -SoloLocal al comando.

La persona invitada abre el enlace terminado en /login y elige un perfil. No necesita instalar software ni conocer una contraseña. La demo usa exclusivamente datos sintéticos. No se deben introducir datos reales de menores o familias.

## Parada

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\detener-demo.ps1
~~~

La parada invalida el enlace. Las pruebas hechas en la base y los archivos de la demo permanecen en volúmenes independientes para el siguiente arranque. Conservar .env.demo: contiene claves generadas localmente necesarias para volver a usar esos datos. No se debe compartir ni añadir a Git.

## Aislamiento y límites

- El túnel solo llega al proxy de la demo. PostgreSQL y la aplicación no publican puertos; Mailpit y el proxy solo publican puertos de comprobación en 127.0.0.1.
- El proxy fija el grupo piloto Lestonnac. Las cabeceras enviadas por visitantes no cambian ese grupo.
- El entorno Demo crea cuentas sintéticas con contraseña aleatoria, no crea una cuenta SuperAdmin y ofrece acceso rápido solo a perfiles del grupo piloto.
- Cualquier persona que reciba el enlace puede acceder a la demo. Compartirlo únicamente con las personas invitadas y detener el túnel al finalizar.
- El enlace cambia al recrear el túnel y no tiene garantía de disponibilidad. Esta modalidad no sustituye un entorno de validación permanente.
- Los correos de la aplicación quedan capturados por Mailpit. El responsable puede verlos en http://127.0.0.1:58025.

El candidato y las comprobaciones realizadas se registran en [Estado del proyecto](../estado-proyecto.md). Una apertura correcta de la página no sustituye las pruebas funcionales y de aislamiento.
