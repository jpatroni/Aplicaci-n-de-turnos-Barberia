# Prefijos telefónicos del selector de WhatsApp

`CodigosTelefonicosPais.cs` contiene una copia local de 206 prefijos para 245
países y territorios. El formulario no necesita consultar un servicio externo.
Los territorios que comparten prefijo aparecen agrupados, por ejemplo Estados
Unidos, Canadá y Caribe (+1). Se persiste el número internacional completo;
no se agrega una columna de país ni se cambian los números existentes.

Fuentes del catálogo:

- Prefijos de [Google libphonenumber](https://github.com/google/libphonenumber/blob/master/resources/PhoneNumberMetadata.xml), excluyendo los códigos de servicios no geográficos (`001`). Licencia Apache 2.0 en `LICENSE-libphonenumber.txt`.
- Nombres en español de [Unicode CLDR](https://github.com/unicode-org/cldr-json/blob/main/cldr-json/cldr-localenames-full/main/es/territories.json). Licencia en `LICENSE-CLDR.txt`.

Para actualizar, agrupar los territorios por `countryCode`, resolver sus nombres
en español y revisar las etiquetas compartidas. No incluir números personales
ni credenciales en los ejemplos.

La unión y separación del prefijo se validan en el servidor. Argentina acepta
el número nacional sin el 0 inicial, ni 15, ni un +54 repetido. Los números ya
guardados con un 9 móvil explícito lo conservan; no se infiere ni se agrega.
El selector no verifica por sí mismo la titularidad ni la entrega de WhatsApp.
