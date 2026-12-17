// Prints the SonarQube result of the CI run, and fails if the quality gate fails.
const host = process.env.SONAR_HOST_URL
const headers = { Authorization: `Basic ${Buffer.from(`${process.env.SONAR_TOKEN}:`).toString('base64')}` }
const admin = { Authorization: `Basic ${Buffer.from('admin:admin').toString('base64')}` }
const key = 'cohort-10-dotnet-20926-ali'

// Failures show up on the run page.
process.on('uncaughtException', (error) => {
  console.log(`::error title=SonarQube report::${error.message}`)
  process.exit(1)
})

const get = async (path, auth = admin) => {
  const response = await fetch(`${host}${path}`, { headers: auth })
  if (!response.ok) throw new Error(`${path}: ${response.status}`)
  return response.json()
}

// The server processes the upload after the scanner returns.
for (let attempt = 0; attempt < 60; attempt++) {
  const { queue, current } = await get(`/api/ce/component?component=${key}`, headers)
  if (queue.length === 0 && current) break
  await new Promise((resolve) => setTimeout(resolve, 3000))
}

const gate = await get(`/api/qualitygates/project_status?projectKey=${key}`)
const metrics = 'bugs,vulnerabilities,code_smells,security_hotspots,coverage,duplicated_lines_density'
const { component } = await get(`/api/measures/component?component=${key}&metricKeys=${metrics}`)
const { issues } = await get(`/api/issues/search?componentKeys=${key}&resolved=false&ps=100`)
const { hotspots } = await get(`/api/hotspots/search?project=${key}&ps=100`)

const where = (component_, line) => `${component_.replace(`${key}:`, '')}:${line ?? '-'}`
const lines = [
  `Quality gate: ${gate.projectStatus.status}`,
  component.measures.map((m) => `${m.metric}=${m.value}`).join(' '),
  // Informational notes go last, so they never hide a real problem.
  ...issues.toSorted((a, b) => Number(a.severity === 'INFO') - Number(b.severity === 'INFO')).map((i) => `${i.severity} ${i.rule} ${where(i.component, i.line)} ${i.message}`),
  ...hotspots.map((h) => `HOTSPOT ${h.ruleKey} ${where(h.component, h.line)} ${h.message}`),
]
console.log(lines.join('\n'))

// An annotation is cut after about 4000 characters, so send a long report in parts.
const parts = ['']
for (const line of lines) {
  if (parts.at(-1).length + line.length > 3500) parts.push('')
  parts[parts.length - 1] += `${line.replaceAll('%', '%25')}%0A`
}
parts.slice(0, 8).forEach((part, index) => console.log(`::notice title=SonarQube ${index + 1}::${part}`))
if (gate.projectStatus.status === 'ERROR') process.exit(1)
