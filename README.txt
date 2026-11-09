# Compilador de Lenguaje Estructurado (Unidades 2, 3 y 4)

Herramienta gráfica desarrollada en C# con Windows Forms para analizar programas mediante las fases léxica, sintáctica y semántica; generar y optimizar código intermedio de tres direcciones; y visualizar su Grafo de Flujo de Control (CFG/GFG).

## Funcionalidades

- **Análisis del lenguaje:** análisis léxico, sintáctico y semántico, con visualización del árbol de sintaxis abstracta (AST) desplegable en una ventana emergente.
- **Código intermedio:** generación del IR original («IR Antes») en formato de tres direcciones y aplicación de seis técnicas de optimización:
  - Constant Folding (plegado de constantes).
  - Constant Propagation (propagación de constantes).
  - Common Subexpression Elimination (eliminación de subexpresiones comunes).
  - Dead Code Elimination (eliminación de código muerto).
  - Unreachable Block Removal (eliminación de bloques inalcanzables).
  - Jump Simplification (simplificación de saltos).
- **Bitácora de transformaciones:** registro de 19 pasadas detalladas, con la justificación de las transformaciones aplicadas.
- **Grafo de Flujo de Control (CFG/GFG):**
  - Vista de tabla con transiciones, predecesores y sucesores.
  - Vista gráfica interactiva y dinámica, dibujada mediante un motor de layout basado en `System.Drawing`, para el flujo original y el optimizado.
- **Bloques básicos:** mapeo y delimitación de bloques básicos impresos directamente en la consola de salida.
- **Guardar Ejemplo:** exportación consolidada en `ejemplos/`, con un archivo `.txt` que contiene el reporte completo y un `.png` con el diagrama visual.

## Lenguaje soportado

- Declaraciones y asignaciones (`int a = 5;`, `a += 2;`, `a++`), `if/else`, `while`, `for`, `break`, `continue`.
- Estructura estilo C# opcional: `using System; public class X { public static void Main() { ... } }`.
- Entrada: `Console.ReadLine()`, `int.Parse(Console.ReadLine())` o `ReadLine()` -> instrucción `READ` (INT 21H).
- Salida: `Console.WriteLine(x)`, `Console.Write(x)`, `print(x)`, `println(x)`.
- Las variables no pueden llamarse `tN` ni `LN` (reservados para temporales y etiquetas del IR).

## Código intermedio (Unidad 2)

Cuádruplas `#N (operador, arg1, arg2, resultado)`: `=`, `+ - * / %`, comparaciones, `READ`, `PRINT`, `IF_FALSE`, `GOTO`, `LABEL`, `RETURN`.
Ejemplo: `int resultado = 4 * 2;` -> `#1 (*, 4, 2, t1)` / `#2 (=, t1, , resultado)`.

## Código objeto (Unidad 4)

- `ir/CodeGenerator.cs` traduce el IR optimizado a TASM de 16 bits (`.MODEL SMALL`), con asignación de registros AX-DX (LRU, con derrame a memoria) y rutinas de lectura/impresión con INT 21H.
- El botón de código objeto genera el reporte de la Unidad 4: IR antes/después, bitácora, tabla del GFG, tabla de asignación de registros, código `.asm` y análisis de resultados.
- Para ejecutar: guardar el `.asm`, ensamblar con `tasm` y `tlink`, y correr el `.exe` (o usar Turbo Assembler GUI).

## Estructura del proyecto

- `src/Compilador.Core/`: biblioteca con el análisis léxico, sintáctico y semántico, el AST y la tabla de símbolos.
- `src/Compilador.UI/`: aplicación Windows Forms y visualización de la interfaz.
- `ir/`: generación y representación del código intermedio y sus optimizaciones.
- `ejemplos/`: ejemplos de entrada y destino de los archivos exportados.
- `Compilador.slnx`: solución que incluye los proyectos `Compilador.Core` y `Compilador.UI`.

## Requisitos

- Windows para ejecutar la interfaz Windows Forms.
- SDK de .NET 10, que es el framework de destino configurado actualmente en los proyectos (`net10.0` y `net10.0-windows`).
- Visual Studio con soporte para el SDK de .NET 10. El proyecto también puede abrirse en Visual Studio 2022+ si la instalación dispone del SDK compatible y de las herramientas de desarrollo de escritorio de .NET.

> Para compilar con .NET 8 habría que adaptar el framework de destino de los proyectos; la configuración actual usa .NET 10.

## Abrir y ejecutar

1. Abre `Compilador.slnx` desde Visual Studio o desde una instalación del SDK compatible.
2. Establece `Compilador.UI` como proyecto de inicio.
3. Compila la solución y ejecuta la aplicación.
4. Carga o escribe un programa en el editor.
5. Sigue el flujo de trabajo sugerido:
   1. Cargar código.
   2. Compilar y revisar los análisis léxico, sintáctico y semántico.
   3. Generar el código intermedio original.
   4. Optimizar el IR y consultar la bitácora de transformaciones.
   5. Ver el AST y el CFG/GFG, en sus vistas de tabla o gráfica.
   6. Guardar un ejemplo para exportar el reporte `.txt` y el diagrama `.png` a `ejemplos/`.
