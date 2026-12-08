const assert = require('node:assert/strict')
const { chromium } = require('playwright')
const { randomUUID } = require('node:crypto')

;(async () => {
  const browser = await chromium.launch({ headless: true })
  try {
    const origen = 'http://localhost:5173'
    const sufijo = randomUUID().slice(0, 8)
    const clave = randomUUID()
    const errores = []
    async function cuenta(nombre) {
      const pagina = await browser.newPage()
      pagina.on('pageerror', error => errores.push(error.message))
      await pagina.goto(origen + '/registro')
      const correo = nombre.toLowerCase() + '-' + sufijo + '@example.test'
      for (const [id, dato] of Object.entries({ nombre, primerApellido: 'Navegador', carrera: 'Ingeniería',
        correo, contrasena: clave, confirmacionContrasena: clave })) await pagina.locator('#acceso-' + id).fill(dato)
      await pagina.locator('#aceptaTerminos').check()
      await pagina.getByRole('button', { name: 'Crear cuenta' }).click()
      await pagina.waitForURL(origen + '/')
      return { pagina, correo }
    }

    const autora = await cuenta('Alicia')
    const marco = await cuenta('Marco')
    const pagina = autora.pagina
    await pagina.getByRole('button', { name: /cerrar sesión/i }).click()
    await pagina.waitForURL('**/login')
    await pagina.locator('#acceso-correo').fill(autora.correo)
    await pagina.locator('#acceso-contrasena').fill(clave)
    await pagina.getByRole('button', { name: 'Entrar' }).click()
    await pagina.waitForURL(origen + '/')

    await pagina.goto(origen + '/iniciativas/nueva')
    const titulo = 'Huerta de navegador ' + sufijo
    for (const [id, dato] of Object.entries({ titulo, resumen: 'Una iniciativa para comprobar el recorrido completo sobre React.',
      descripcion: 'Los participantes pueden consultar el detalle después de pasar por el formulario principal.',
      problema: 'Comprobar que el flujo conserva las reglas.', beneficiarios: 'Comunidad académica', participantes: '3' }))
      await pagina.locator('#iniciativa-' + id).fill(dato)
    await pagina.locator('#iniciativa-tipo').selectOption('Idea')
    await pagina.locator('#iniciativa-categoria').selectOption('Tecnología')
    await pagina.locator('#iniciativa-visibilidad').selectOption('publica')
    await pagina.getByRole('checkbox', { name: 'React', exact: true }).check()
    await pagina.getByRole('button', { name: 'Registrar iniciativa' }).click()
    await pagina.waitForURL('**/iniciativas/*', { timeout: 10000 })
    await pagina.getByRole('heading', { name: titulo, exact: true }).waitFor()
    const detalle = pagina.url()
    await pagina.goto(detalle + '/editar')
    await pagina.locator('#iniciativa-titulo').fill(titulo + ' actualizada')
    await pagina.getByRole('button', { name: 'Guardar cambios' }).click()
    await pagina.waitForURL(detalle)
    await pagina.getByRole('heading', { name: titulo + ' actualizada', exact: true }).waitFor()

    await marco.pagina.goto(detalle + '/solicitar')
    await marco.pagina.locator('#solicitud-mensaje').fill('Puedo colaborar con la interfaz del proyecto.')
    await marco.pagina.locator('#solicitud-competencias').selectOption(['React'])
    await marco.pagina.locator('#solicitud-disponibilidad').fill('Martes')
    await marco.pagina.getByRole('button', { name: 'Guardar solicitud' }).click()
    await marco.pagina.waitForURL('**/mis-solicitudes')
    await marco.pagina.getByRole('button', { name: 'Editar' }).click()
    await marco.pagina.locator('#solicitud-disponibilidad').fill('Jueves')
    await marco.pagina.getByRole('button', { name: 'Guardar solicitud' }).click()
    await marco.pagina.getByText('Jueves', { exact: false }).waitFor()

    await pagina.goto(origen + '/solicitudes-recibidas')
    await pagina.locator('article').getByText(titulo + ' actualizada', { exact: false }).first().waitFor()
    pagina.once('dialog', dialogo => dialogo.accept())
    await pagina.getByRole('button', { name: 'Aceptar', exact: true }).click()
    await pagina.getByText('Solicitud aceptada. El solicitante ya forma parte del equipo.', { exact: true }).waitFor()
    await pagina.goto(detalle + '/equipo')
    await pagina.getByText('Marco', { exact: true }).waitFor()
    await pagina.goto(detalle)
    pagina.once('dialog', dialogo => dialogo.accept())
    await pagina.getByRole('button', { name: 'Eliminar', exact: false }).click()
    await pagina.getByText('La iniciativa tenía información relacionada y se archivó para conservarla.', { exact: true }).waitFor()
    await pagina.getByRole('button', { name: /cerrar sesión/i }).click()
    await pagina.waitForURL('**/login')
    assert.deepEqual(errores, [])
    console.log('Chromium: registro, entrada, edición de iniciativa, solicitud, edición de solicitud, aceptación, incorporación, archivo y salida correctos.')
  } finally {
    await browser.close()
  }
})().catch(error => { console.error(error); process.exitCode = 1 })
