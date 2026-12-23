"""Pruebas en memoria y lectura del archivo local, sin consultas al sistema."""

import unittest

from comprobar import ARCHIVO, validar


class PruebasDeReglas(unittest.TestCase):
    def test_archivo_del_usuario(self):
        validar(ARCHIVO.read_text(encoding="utf-8-sig"))

    def test_sin_reglas(self):
        self.assertEqual(validar("{}"), {})

    def test_puertos_limite_y_ambitos(self):
        texto = '{"1":{"expected_scope":"localhost"},"65535":{"expected_scope":"network"}}'
        self.assertEqual(len(validar(texto)), 2)

    def test_numero_invalido(self):
        for clave in ("", "0", "-1", "080", "65536", "1.5", "abc", "１２"):
            with self.subTest(clave=clave), self.assertRaises(ValueError):
                validar('{"' + clave + '":{"expected_scope":"localhost"}}')

    def test_repeticiones(self):
        for texto in (
            '{"80":{"expected_scope":"localhost"},"80":{"expected_scope":"network"}}',
            '{"80":{"expected_scope":"localhost","expected_scope":"network"}}',
        ):
            with self.assertRaises(ValueError):
                validar(texto)

    def test_campos_y_ambitos_invalidos(self):
        for texto in (
            '[]', '{"80":{}}', '{"80":null}', '{"80":{"expected_scope":"otro"}}',
            '{"80":{"expected_scope":"localhost","extra":"dato"}}',
        ):
            with self.assertRaises(ValueError):
                validar(texto)

    def test_sintaxis_json(self):
        with self.assertRaises(ValueError):
            validar('{"80":{"expected_scope":"localhost"},}')


if __name__ == "__main__":
    unittest.main()
