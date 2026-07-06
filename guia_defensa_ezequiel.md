# Guía de Defensa del Proyecto - Ezequiel Saavedra

Esta guía contiene las explicaciones simples y técnicas de tus tareas asignadas en el juego **"Catacumbas Whitemore"** para que puedas repasar y responder con total seguridad si el docente te hace preguntas.

---

## 1. Inteligencia Artificial del Cuidador (`EnemyPatrol.cs` y FSM)

### ¿Qué hiciste?
Programaste el cerebro y las decisiones lógicas del enemigo utilizando una **FSM (Máquina de Estados Finitos)**.

### Explicación simple
El enemigo cambia de comportamiento según lo que pasa en el juego. Tiene cuatro estados básicos:
* **Patrol (Patrulla):** Camina de forma pacífica siguiendo waypoints.
* **Chase (Persecución):** Corre hacia el jugador si lo ve o escucha.
* **Wander (Búsqueda):** Camina buscando en áreas lejanas si el jugador se esconde.
* **Attack (Ataque):** Golpea al jugador si lo alcanza.

### Ejemplo para responder al docente
> *"Profesor, desarrollé una FSM (Máquina de Estados Finitos) para estructurar los comportamientos del Cuidador. Al iniciar el nivel, implementé una corrutina que lo mantiene inactivo y oculto por 5 segundos para darle un margen de preparación al jugador. Si el jugador hace ruido corriendo o entra en su cono de visión, la IA realiza una transición inmediata al estado de Persecución. Si el jugador logra esconderse, la IA cambia al estado Wander, calcula un vector opuesto al escondite y se aleja a patrullar zonas lejanas para no hacer camp sobre el jugador."*

---

## 2. Algoritmo de Búsqueda de Caminos A* (`Pathfinding2D`)

### ¿Qué hiciste?
Implementaste el algoritmo matemático que busca el camino más rápido y óptimo para llegar al jugador esquivando las esquinas y los muros.

### Explicación simple
Como el mapa es un laberinto cerrado de piedra, el enemigo no puede ir en línea recta porque chocaría. El algoritmo A* escanea la grilla de colisiones del mapa y dibuja una ruta transitable nodo por nodo hacia el jugador.

### Ejemplo para responder al docente
> *"Para resolver la navegación en un entorno cerrado y laberíntico, implementé un algoritmo de búsqueda de caminos A* en dos dimensiones. Con el fin de cuidar el rendimiento y evitar tirones (lags), el camino hacia el jugador no se calcula en cada frame del juego, sino que se actualiza mediante una llamada optimizada cada 0.25 segundos durante el estado de persecución."*

---

## 3. Steering Behaviors (Comportamientos de Direccionamiento)

### ¿Qué hiciste?
Creaste un sistema para que el enemigo se mueva fluidamente por los pasillos estrechos de las catacumbas, doblando esquinas de forma natural sin trabarse.

### Explicación simple
En lugar de usar físicas rígidas (que harían que el enemigo rebote bruscamente), el script proyecta un mapa de 24 direcciones alrededor del enemigo. Si detecta paredes en alguna dirección, le resta importancia a ese vector y avanza por las direcciones más libres. Además, si choca de lado con un muro, se desliza usando la normal de la pared.

### Ejemplo para responder al docente
> *"Debido a que los pasillos de las catacumbas son estrechos (de 1 unidad de ancho), las físicas tradicionales de Unity hacían que el enemigo chocara y se quedara atascado en las esquinas. Lo solucioné implementando Steering Behaviors con un mapa de interés de 24 vectores direccionales (de 15 grados cada uno) y escaneo radial de colisionadores a 1.2 unidades de distancia. Si el enemigo toca un muro lateral, el script proyecta el movimiento de forma paralela utilizando el producto punto de la normal (Vector2.Dot) del obstáculo, logrando que se deslice fluidamente."*

---

## 4. Sensor de Pánico del Cuidador

### ¿Qué hiciste?
Conectaste el miedo del jugador con la percepción del enemigo.

### Explicación simple
Si el jugador tiene mucho pánico (más del 80%), empieza a respirar más fuerte y a agitarse. Esto hace que el enemigo sea capaz de detectarlo desde mucho más lejos (+5 unidades de rango).

### Ejemplo para responder al docente
> *"Establecí una conexión mecánica entre el sistema de pánico de Edmund (el jugador) y la capacidad sensorial de la IA. Si el pánico acumulado del jugador supera el umbral crítico del 80%, el rango de detección de la IA se expande en 5 unidades. Esto representa que el enemigo puede oler su miedo o escuchar su respiración agitada a mayor distancia, volviendo la evasión más tensa."*

---

## 5. Creador de Rutas en Runtime (`CreadorRutaEnemigoRuntime.cs`)

### ¿Qué hiciste?
Creaste una herramienta visual de desarrollo que permite configurar las rutas del enemigo directamente dentro del juego en ejecución.

### Explicación simple
En lugar de crear la ruta a mano escribiendo números y coordenadas aburridas en el editor de Unity, creaste un script que te permite mantener presionado Ctrl y hacer clics en el mapa del juego para crear el camino del enemigo. Este camino se guarda en un archivo de texto JSON y se carga en caliente.

### Ejemplo para responder al docente
> *"Para acelerar el diseño de niveles, programé un creador de rutas en tiempo de ejecución. Con esta herramienta, manteniendo presionado Ctrl + Clic en el juego en ejecución, podemos ir trazando la ruta de patrulla del enemigo visualmente. El script dibuja una línea guía en pantalla con un degradado de color y guarda los nodos en formato JSON en 'ruta_enemigo.json', de modo que la IA los lee e integra de forma permanente."*

---

## 6. Control Físico y Animaciones de Edmund Grey (`PlayerController.cs`)

### ¿Qué hiciste?
Configuraste las físicas básicas, el control de sprint y las animaciones del personaje jugador en perspectiva cenital (top-down).

### Explicación simple
Hiciste que el personaje se mueva con teclado, que corra con Shift, que no camine más rápido cuando va en diagonal y que se activen las animaciones correctas.

### Ejemplo para responder al docente
> *"Programé el movimiento físico de Edmund en perspectiva cenital utilizando el componente Rigidbody2D configurado con gravedad cero. Para garantizar que el personaje no avance a mayor velocidad cuando se desplaza en diagonal (al presionar W y D juntas, por ejemplo), apliqué la normalización del vector de entrada ('movementInput.Normalize()'). También configuré la máquina de estados de animación del jugador ('Player_Idle', 'Player_Walk', 'Player_Run') para que cambien sin redundancias de cálculo en ejecución."*

---

## 7. Redacción del GDD y Concepto General

### ¿Qué hiciste?
Escribiste la historia, la premisa y el diseño mecánico del juego.

### Explicación simple
Creaste la historia del detective Edmund Grey, el antagonista Lord Whitemore y diseñaste cómo se generaría la tensión sin combate usando la linterna y el aceite.

### Ejemplo para responder al docente
> *"Coordiné la redacción del GDD, asegurando la coherencia entre las mecánicas y la experiencia buscada. Detallé la premisa del Londres victoriano de 1889, el diseño de los personajes y la estructura de tensión por zonas, justificando las decisiones de diseño en base a referentes de terror psicológico como Amnesia y Outlast."*
