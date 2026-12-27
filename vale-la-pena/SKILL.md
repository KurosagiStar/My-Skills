---
name: vale-la-pena
description: Antes de empezar o ampliar un proyecto de desarrollo, averigua qué busca el usuario (arreglar algo, ahorrar recursos, tener una alternativa diaria, estética, aprender, publicar), mide el beneficio real en su equipo y da un veredicto claro de si vale la pena, antes de escribir código. Usar al empezar a trabajar en un repositorio nuevo o un fork, cuando se pida crear, rediseñar, portar, reescribir o sustituir una aplicación o una parte del sistema, instalar u optimizar algo por lo que promete (menos RAM, más velocidad), o cuando se pregunte si algo merece la pena, compensa o es utilizable. No usar en arreglos pequeños, preguntas sueltas ni pasos de un plan cuyo objetivo ya se conoce.
---

# ¿Vale la pena?

## Regla principal
El usuario debe conocer el beneficio real y lo que pierde **antes** de que se escriba código, no después. Un "no compensa" a tiempo es un buen resultado.

## 1. Preguntar el objetivo
Si no está claro en lo que ya dijo, haz **una** pregunta corta con opciones, y que pueda elegir varias:

- Arreglar un problema concreto
- Ahorrar recursos (RAM, CPU, disco, batería)
- Ir más rápido en una tarea
- Tener una alternativa para el uso diario
- Estética o comodidad
- Aprender o publicar un proyecto propio

Si ya lo dijo, no preguntes: resúmelo en una línea y sigue. No repitas la pregunta en cada tarea del mismo proyecto.

## 2. Medir la situación actual
Solo lectura, sin instalar ni cambiar nada, y en pocos minutos.

- Mide en **su** equipo lo que se quiere mejorar: memoria, tiempo, tamaño o número de pasos.
- Mira qué ocupa más de verdad. Si el objetivo es ahorrar y el gasto grande está en otra parte, dilo.
- Compara siempre lo mismo: memoria en RAM con memoria en RAM, no con memoria reservada.
- Si no se puede medir, di que es una estimación y de dónde sale.

Para la memoria en Windows (la columna que muestra el Administrador de tareas):

```powershell
Get-CimInstance Win32_PerfRawData_PerfProc_Process | Where-Object Name -notin '_Total','Idle' |
  Group-Object { $_.Name -replace '#\d+$' } |
  ForEach-Object { [pscustomobject]@{ Proceso = $_.Name; MB = [math]::Round(($_.Group | Measure-Object WorkingSetPrivate -Sum).Sum / 1MB) } } |
  Sort-Object MB -Descending | Select-Object -First 15
```

## 3. Contrastar lo que promete
- Busca cómo se midió cada cifra del README o de las noticias, quién la midió y qué salvedades tiene.
- Pasa los porcentajes relativos a absolutos: "87 % menos" de 366 MB son 320 MB, un 1 % de 32 GB.
- Comprueba si lo que se sustituye deja de ejecutarse o sigue cargado detrás. Si sigue, no hay ahorro: se suma.
- Mira si ya existe algo que lo resuelva: un ajuste del sistema, un programa instalado u otro proyecto.

## 4. Contar lo que cuesta
- Qué deja de funcionar o funciona peor, sobre todo lo que el usuario usa a diario.
- Riesgo y cómo volver atrás: permisos de administrador, arranque del sistema, pérdida de datos.
- Trabajo y mantenimiento, por ejemplo seguir los cambios del proyecto original en un fork.

## 5. Dar el veredicto
Corto y con el resultado primero:

1. **Sí**, **no** o **solo para una parte**, según el objetivo que dijo.
2. La ganancia en absoluto y en porcentaje del total.
3. Lo que perdería.
4. La alternativa más barata que consigue casi lo mismo, si existe.
5. Qué está medido y qué es estimación.

Termina con una sola pregunta: si sigue, si prueba primero algo pequeño o si lo deja. Si tenía varios objetivos, da un veredicto para cada uno.

Que sea un "no" para un objetivo no lo es para otro: algo que no ahorra memoria puede gustarle más o servirle para aprender. No lo desanimes; dale el dato y deja que decida.

## 6. Durante el proyecto
- Si aparece un dato que cambia el veredicto, dilo en ese momento, aunque ya haya trabajo hecho.
- Si el usuario cambia de objetivo o pide una parte nueva grande, repite los pasos 2 a 5 solo para esa parte.
- Si decide seguir a pesar de un "no", hazlo bien y no insistas.
