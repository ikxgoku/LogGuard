"""Paso 2 de LogGuard. Solo valida el archivo local de reglas."""

import json
from pathlib import Path


ARCHIVO = Path(__file__).with_name("rules.json")


def sin_duplicados(pares):
    resultado = {}
    for clave, valor in pares:
        if clave in resultado:
            raise ValueError("Hay una clave repetida. Revisa los puertos y los campos.")
        resultado[clave] = valor
    return resultado


def validar(texto):
    reglas = json.loads(texto, object_pairs_hook=sin_duplicados)
    if not isinstance(reglas, dict):
        raise ValueError("Las reglas deben estar entre llaves { }.")
    for puerto, regla in reglas.items():
        if not (puerto.isascii() and puerto.isdecimal() and len(puerto) <= 5
                and not puerto.startswith("0") and int(puerto) <= 65535):
            raise ValueError("Usa puertos del 1 al 65535 sin ceros iniciales.")
        if not isinstance(regla, dict) or set(regla) != {"expected_scope"}:
            raise ValueError(f"El puerto {puerto} debe tener solo el campo expected_scope.")
        if regla["expected_scope"] not in ("localhost", "network"):
            raise ValueError(f'En el puerto {puerto} usa "localhost" o "network".')
    return reglas


def main():
    try:
        reglas = validar(ARCHIVO.read_text(encoding="utf-8-sig"))
    except FileNotFoundError:
        print("Falta rules.json junto a comprobar.py. Comprueba que no termine en .txt.")
    except OSError:
        print("No se pudo leer rules.json. Comprueba los permisos del archivo.")
    except UnicodeDecodeError:
        print("Guarda rules.json en formato UTF-8.")
    except json.JSONDecodeError as error:
        print(f"JSON inválido en la línea {error.lineno}, columna {error.colno}.")
    except RecursionError:
        print("Hay demasiados niveles de llaves o corchetes en rules.json.")
    except ValueError as error:
        print(f"Reglas inválidas. {error}")
    else:
        print(f"OK | rules.json | Reglas válidas: {len(reglas)}")
        for puerto in sorted(reglas, key=int):
            print(f"TCP {puerto} -> {reglas[puerto]['expected_scope']}")
        print("Solo se comprobó el archivo. No se consultaron puertos.")
        return 0
    return 1


if __name__ == "__main__":
    raise SystemExit(main())
