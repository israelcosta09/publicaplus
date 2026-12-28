# Regra: localização de agentes

O projeto usa Antigravity. Todo agente novo deve ser criado em `.agent/workflows/<nome>.md` (com cabeçalho YAML: name, description, tools), para poder ser chamado. Nunca em `.github/agents` nem como skill em `.agent/skills`.
