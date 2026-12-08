import assert from 'node:assert/strict'
import { randomUUID } from 'node:crypto'

const base = process.env.API_URL ?? 'http://localhost:5080/api'
const origen = process.env.CLIENT_ORIGIN ?? 'http://localhost:5173'
const sufijo = randomUUID().slice(0, 8)
const clave = randomUUID()
const visitante = { cookie: '' }
let casos = 0

async function peticion(ruta, estado, { cliente = visitante, metodo = 'GET', cuerpo, json, origin = origen } = {}) {
  const headers = { Origin: origin, Connection: 'close' }
  if (cliente.cookie) headers.Cookie = cliente.cookie
  if (cuerpo !== undefined || json !== undefined) headers['Content-Type'] = 'application/json'
  const respuesta = await fetch(base + ruta, { method: metodo, headers, body: json ?? JSON.stringify(cuerpo) })
  if (origin === origen) assert.equal(respuesta.headers.get('Access-Control-Allow-Origin'), origen)
  const texto = await respuesta.text()
  assert.equal(respuesta.status, estado, `${metodo} ${ruta}: ${texto}`)
  if (respuesta.status === 204) assert.equal(texto, '')
  const datos = texto ? JSON.parse(texto) : null
  if (estado >= 400) {
    assert.equal(typeof datos.error.code, 'string')
    assert.equal(typeof datos.error.message, 'string')
    assert.ok(datos.error.fields && !Array.isArray(datos.error.fields))
  }
  const cookie = respuesta.headers.get('Set-Cookie')
  if (cookie) {
    assert.match(cookie, /httponly/i)
    assert.match(cookie, /samesite=lax/i)
    cliente.cookie = cookie.split(';')[0]
  }
  casos++
  return datos
}

async function registrar(nombre) {
  const cliente = { cookie: '' }
  const correo = `${nombre.toLowerCase()}.${sufijo}@example.test`
  const datos = { nombre, primerApellido: 'Prueba', correo, contrasena: clave,
    confirmacionContrasena: clave, tipoMiembro: 'estudiante', carrera: 'Ingeniería', aceptaTerminos: true }
  const perfil = await peticion('/auth/register', 201, { cliente, metodo: 'POST', cuerpo: datos })
  assert.equal(perfil.correo, correo)
  assert.ok(perfil.id && cliente.cookie && !Object.hasOwn(perfil, 'hash') && !Object.hasOwn(perfil, 'contrasena'))
  return { cliente, correo, id: perfil.id, datos }
}

await peticion('/health', 200)
await peticion('/auth/me', 401)
await peticion('/auth/login', 400, { metodo: 'POST', json: '{' })
const invalido = await peticion('/auth/login', 400,
  { metodo: 'POST', cuerpo: { correo: 'invalido@example.test', contrasena: clave, activo: true } })
assert.equal(invalido.error.code, 'VALIDATION_ERROR')
const grande = await peticion('/auth/login', 413, { metodo: 'POST', cuerpo: { correo: 'a'.repeat(33_000) } })
assert.equal(grande.error.code, 'BODY_TOO_LARGE')
const bloqueado = await peticion('/health', 403, { origin: 'http://localhost:5199' })
assert.equal(bloqueado.error.code, 'ORIGIN_FORBIDDEN')
const previo = await fetch(base + '/initiatives', {
  method: 'OPTIONS', headers: {
    Origin: origen, 'Access-Control-Request-Method': 'POST', 'Access-Control-Request-Headers': 'Content-Type'
  }
})
assert.equal(previo.status, 204)
assert.equal(previo.headers.get('Access-Control-Allow-Origin'), origen)
assert.equal(previo.headers.get('Access-Control-Allow-Credentials'), 'true')
casos++

const autor = await registrar('Autora')
const participante = await registrar('Participante')
const otro = await registrar('Visitante')
await peticion('/auth/register', 409, { metodo: 'POST', cuerpo: autor.datos })
await peticion('/auth/login', 401,
  { metodo: 'POST', cuerpo: { correo: autor.correo, contrasena: 'incorrecta' } })
const anterior = { cookie: autor.cliente.cookie }
await peticion('/auth/login', 200,
  { cliente: autor.cliente, metodo: 'POST', cuerpo: { correo: autor.correo.toUpperCase(), contrasena: clave } })
assert.notEqual(autor.cliente.cookie, anterior.cookie)
await peticion('/auth/me', 401, { cliente: anterior })
assert.equal((await peticion('/auth/me', 200, autor)).id, autor.id)
assert.ok(!Object.hasOwn(await peticion('/users/' + autor.id, 200, participante), 'correo'))
const usuarios = await peticion('/users?q=Autora&available=true&sort=nombre-desc', 200, autor)
assert.ok(usuarios.total > 0)
assert.ok(usuarios.items.every(u => !Object.hasOwn(u, 'correo')))
const competencias = await peticion('/skills?q=React', 200, autor)
assert.deepEqual(competencias.items, [{ id: 'React', nombre: 'React', categoria: 'Colaboración' }])
const categoria = await peticion('/categories/Tecnolog%C3%ADa', 200, autor)
assert.equal(categoria.categoria, null)

const formulario = {
  titulo: 'Huerta de prueba ' + sufijo, tipo: 'Idea', resumen: 'Resumen para una iniciativa de prueba reproducible.',
  descripcion: 'Detalle suficiente para comprobar el acceso completo a una iniciativa de prueba.',
  problema: 'Se necesita una prueba reproducible.', beneficiarios: 'Comunidad',
  categoria: 'Tecnología', competencias: ['React', 'JavaScript'], participantesEstimados: 2,
  visibilidad: 'restringida', etiquetas: ['huerta']
}
await peticion('/initiatives', 401, { metodo: 'POST', cuerpo: formulario })
await peticion('/initiatives', 400, { ...autor, metodo: 'POST', cuerpo: { ...formulario, competencias: ['inventada'] } })
const iniciativa = await peticion('/initiatives', 201, { ...autor, metodo: 'POST', cuerpo: formulario })
assert.equal(iniciativa.propietarioId, autor.id)
assert.equal(iniciativa.integrantesActuales, 1)
const ruta = '/initiatives/' + iniciativa.id
await peticion(ruta, 404)
await peticion('/initiatives?scope=owned', 401)
const listaRestringida = await peticion('/initiatives?q=' + sufijo, 200, participante)
assert.equal(listaRestringida.items.length, 1)
assert.equal(listaRestringida.items[0].accesoCompleto, false)
assert.ok(!Object.hasOwn(listaRestringida.items[0], 'descripcion'))
const detalleRestringido = await peticion(ruta, 200, participante)
assert.equal(detalleRestringido.accesoCompleto, false)
assert.ok(!Object.hasOwn(detalleRestringido, 'equipo'))
await peticion(ruta + '/team', 403, participante)
await peticion(ruta, 403, { ...participante, metodo: 'PUT', cuerpo: formulario })
const editada = await peticion(ruta, 200, { ...autor, metodo: 'PUT',
  cuerpo: { ...formulario, competencias: ['JavaScript', 'React'], etiquetas: ['huerta', 'edición'] } })
assert.deepEqual(editada.competencias, ['JavaScript', 'React'])
assert.deepEqual(editada.etiquetas, ['huerta', 'edición'])
const filtrada = await peticion('/initiatives?scope=owned&skill=React&spaces=true&sort=titulo-desc&q=' + sufijo, 200, autor)
assert.equal(filtrada.items[0].descripcion, formulario.descripcion)
const vacia = await peticion('/initiatives?scope=owned&page=200', 200, autor)
assert.deepEqual(vacia.items, [])
assert.equal(vacia.page, 200)
await peticion('/initiatives?desconocido=1', 400, autor)

const formato = { mensaje: 'Puedo apoyar en el desarrollo.', competencias: ['React'], disponibilidad: 'Martes' }
const solicitud = await peticion(ruta + '/requests', 201, { ...participante, metodo: 'POST', cuerpo: formato })
assert.equal(solicitud.solicitanteId, participante.id)
assert.equal(solicitud.estado, 'pendiente')
assert.equal(solicitud.fechaDecision, null)
assert.equal(solicitud.rolSolicitado, 'Colaborador')
assert.equal(solicitud.iniciativa.id, iniciativa.id)
await peticion(ruta + '/requests', 409, { ...participante, metodo: 'POST', cuerpo: formato })
const segunda = await peticion(ruta + '/requests', 201, { ...otro, metodo: 'POST', cuerpo: formato })
const recibidas = await peticion('/requests?scope=received&initiativeId=' + iniciativa.id + '&skill=React&status=pendiente&size=1', 200, autor)
assert.equal(recibidas.total, 2)
assert.equal(recibidas.items.length, 1)
const solicitudRuta = '/requests/' + solicitud.id
await peticion(solicitudRuta, 403, otro)
const modificada = await peticion(solicitudRuta, 200, { ...participante, metodo: 'PUT',
  cuerpo: { ...formato, competencias: ['JavaScript', 'React'], disponibilidad: 'Jueves' } })
assert.deepEqual(modificada.competencias, ['JavaScript', 'React'])
assert.equal(modificada.disponibilidad, 'Jueves')
await peticion(solicitudRuta + '/status', 403, { ...participante, metodo: 'PATCH', cuerpo: { estado: 'aceptada' } })
const aceptada = await peticion(solicitudRuta + '/status', 200, { ...autor, metodo: 'PATCH',
  cuerpo: { estado: 'aceptada', respuesta: 'Gracias por participar.' } })
assert.equal(aceptada.estado, 'aceptada')
assert.ok(aceptada.fechaDecision.endsWith('Z'))
await peticion(solicitudRuta, 409, { ...participante, metodo: 'PUT', cuerpo: formato })
await peticion('/requests/' + segunda.id + '/status', 409, { ...autor, metodo: 'PATCH', cuerpo: { estado: 'aceptada' } })
await peticion('/requests/' + segunda.id + '/status', 200, { ...otro, metodo: 'PATCH', cuerpo: { estado: 'cancelada' } })
const equipo = await peticion(ruta + '/team', 200, autor)
assert.deepEqual(equipo.miembros.map(m => m.usuarioId), [autor.id, participante.id])
await peticion(ruta + '/team/' + participante.id, 204, { ...autor, metodo: 'DELETE' })
assert.deepEqual(await peticion(ruta, 200, { ...autor, metodo: 'DELETE' }), { accion: 'archivada', id: iniciativa.id })
const historica = await peticion(solicitudRuta, 200, participante)
assert.deepEqual(historica.iniciativa, { id: iniciativa.id, titulo: 'Iniciativa no disponible', estado: 'No disponible', propietarioId: 'no-disponible' })
const temporal = await peticion('/initiatives', 201, { ...autor, metodo: 'POST', cuerpo: formulario })
await peticion('/initiatives/' + temporal.id, 204, { ...autor, metodo: 'DELETE' })
await peticion('/initiatives/' + temporal.id, 404, autor)
const paraArchivar = await peticion('/initiatives', 201, { ...autor, metodo: 'POST', cuerpo: formulario })
await peticion('/initiatives/' + paraArchivar.id + '/archive', 200, { ...autor, metodo: 'PATCH' })

const conservada = { cookie: participante.cliente.cookie }
await peticion('/auth/logout', 204, { ...participante, metodo: 'POST' })
await peticion('/auth/me', 401, { cliente: conservada })
console.log(`Contrato .NET: ${casos} comprobaciones HTTP completadas.`)
