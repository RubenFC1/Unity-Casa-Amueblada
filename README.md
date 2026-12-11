# Casa amueblada en Unity

Práctica escolar de Realidad Virtual. Una casa explorable en primera persona, con comedor, vajilla y un Volkswagen Beetle modelados en 3ds Max, sala, cochera y espejo en tiempo real. Incluye puerta interactiva, luces normales y modo disco, bocina con lista de música y audio 3D, pasos y cinco corazones decorativos.

**Autor:** Rubén Antonio Flores Cedillo  
**Tecnologías:** Unity **6000.6.6f1**, C#, URP 17.6.0, Input System, Autodesk 3ds Max 2027 y FBX.

## Abrir y ejecutar

1. Ejecuta `git clone https://github.com/RubenFC1/Unity-Casa-Amueblada.git` o descarga el ZIP desde **Code → Download ZIP**.
2. En Unity Hub, añade la carpeta que contiene `Assets`, `Packages` y `ProjectSettings`. Abre con **6000.6.6f1** y espera a que Unity restaure paquetes e importe archivos. La primera apertura requiere acceso a los registros de paquetes de Unity.
3. Abre **`Assets/Scenes/CasaAmueblada.unity`** y pulsa **Play**. Para generar el ejecutable, usa el perfil Windows y selecciona esa escena como inicial.

| Control | Acción |
|---|---|
| WASD o flechas | Desplazarse |
| Ratón | Mirar |
| E | Abrir/cerrar puerta, accionar cualquiera de los dos apagadores o pausar/reanudar la bocina al apuntar |
| B / N cerca de la bocina | Canción anterior / siguiente |
| Esc / clic | Liberar / volver a capturar el cursor |

El primer contacto con la bocina inicia la lista. Las canciones avanzan automáticamente. Las pistas, efectos e imágenes de terceros conservan los derechos de sus titulares.

![Comedor y vajilla en Unity](docs/comedor.png)
![Exterior y Beetle en Unity](docs/exterior.png)
