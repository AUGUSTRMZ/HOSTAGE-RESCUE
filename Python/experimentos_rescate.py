# ejecutamos las dos estrategias sin modificar las reglas del banco
from pathlib import Path
from time import perf_counter
import argparse
import json
import platform
from importlib.metadata import version

import pandas as pd
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
import seaborn as sns
from mesa.batchrunner import batch_run
from mesa.datacollection import DataCollector
from modelo_rescate import BancoModel

BASE = Path(__file__).resolve().parent
ESTRATEGIAS = ['aleatoria', 'coordinada']
MAX_TURNOS = 3000


# extendemos el modelo solo para medir los resultados de cada partida
class BancoExperimento(BancoModel):
    def __init__(self, ruta_plano, estrategia, seed=None):
        super().__init__(ruta_plano=ruta_plano, estrategia=estrategia, seed=seed)
        self.tiempo_total = 0.0
        # conservamos el registro original de la simulacion
        self.registro_original = self.datacollector
        # este registro adicional tiene una fila por turno y no por policia
        self.datacollector = DataCollector(model_reporters={
            'Turnos': 'turno',
            'Rescatados': 'rescatados',
            'Perdidos': 'perdidos',
            'Dano': 'dano_total',
            'Resultado': 'resultado',
            'Terminado': 'terminado',
            'TiempoPasoMs': lambda m: 1000 * m.tiempo_total / max(m.turno, 1),
        })
        self.datacollector.collect(self)

    def step(self):
        # medimos el turno original incluyendo su registro de datos
        registro_experimento = self.datacollector
        self.datacollector = self.registro_original
        inicio = perf_counter()
        try:
            super().step()
        finally:
            self.tiempo_total += perf_counter() - inicio
            self.datacollector = registro_experimento
        # batch run necesita running para detener la partida
        self.running = not self.terminado and self.turno < MAX_TURNOS
        self.datacollector.collect(self)


# agrupamos una sola observacion por partida
def resumir(datos):
    datos = datos.copy()
    datos['Victoria'] = datos['Resultado'].eq('victoria').astype(int)
    datos.loc[~datos['Terminado'].astype(bool), 'Resultado'] = 'limite_turnos'
    resumen = datos.groupby('estrategia', sort=False).agg(
        Partidas=('RunId', 'size'),
        Victorias=('Victoria', 'sum'),
        Rescatados_media=('Rescatados', 'mean'),
        Perdidos_media=('Perdidos', 'mean'),
        Dano_medio=('Dano', 'mean'),
        Turnos_media=('Turnos', 'mean'),
        TiempoPasoMs_media=('TiempoPasoMs', 'mean'),
    ).reindex(ESTRATEGIAS)
    resumen['Victorias_pct'] = resumen['Victorias'] / resumen['Partidas'] * 100
    causas = pd.crosstab(datos['estrategia'], datos['Resultado']).reindex(
        index=ESTRATEGIAS,
        columns=['victoria', 'derrota_rehenes', 'derrota_derrumbe', 'sin_rehenes', 'limite_turnos'],
        fill_value=0,
    )
    diferencias = []
    for metrica in ['Rescatados', 'Perdidos', 'Dano', 'Turnos', 'TiempoPasoMs', 'Victoria']:
        pares = datos.pivot(index='seed', columns='estrategia', values=metrica)
        delta = pares['coordinada'] - pares['aleatoria']
        factor = 100 if metrica == 'Victoria' else 1
        diferencias.append({'Metrica': 'Victorias_pp' if metrica == 'Victoria' else metrica,
                            'Coordinada_menos_aleatoria': delta.mean() * factor})
    return datos, resumen, causas, pd.DataFrame(diferencias)


# guardamos graficas individuales para la presentacion
def graficar(datos, resumen, causas, salida):
    sns.set_theme(style='whitegrid', context='talk')
    nombres = {'aleatoria': 'Aleatoria', 'coordinada': 'Coordinada'}
    visual = datos.assign(Estrategia=datos['estrategia'].map(nombres))
    orden = ['Aleatoria', 'Coordinada']
    fig, ax = plt.subplots(figsize=(8, 5))
    barras = ax.bar(orden, resumen['Victorias_pct'])
    ax.bar_label(barras, fmt='%.1f%%', padding=4)
    ax.set(title='Porcentaje de victorias', ylabel='Victorias (%)', ylim=(0, 110))
    fig.tight_layout()
    fig.savefig(salida / '01_victorias.png', dpi=220)
    plt.close(fig)
    metricas = [('Rescatados', 'Rehenes rescatados', '02_rescatados'),
                ('Perdidos', 'Rehenes perdidos', '03_perdidos'),
                ('Dano', 'Daño estructural final', '04_dano'),
                ('Turnos', 'Turnos por partida', '05_turnos'),
                ('TiempoPasoMs', 'Tiempo promedio por paso (ms)', '06_tiempo_paso')]
    for columna, titulo, archivo in metricas:
        fig, ax = plt.subplots(figsize=(8, 5))
        sns.boxplot(data=visual, x='Estrategia', y=columna, order=orden, ax=ax)
        medias = visual.groupby('Estrategia')[columna].mean().reindex(orden)
        ax.scatter(range(2), medias, marker='D', zorder=5, label='Media')
        ax.set(title=titulo, xlabel='', ylabel=titulo)
        ax.legend(loc='best', fontsize=10)
        fig.tight_layout()
        fig.savefig(salida / f'{archivo}.png', dpi=220)
        plt.close(fig)
    fig, ax = plt.subplots(figsize=(10, 6))
    causas.rename(index=nombres, columns={
        'victoria': 'Victoria', 'derrota_rehenes': 'Pérdida de rehenes',
        'derrota_derrumbe': 'Derrumbe', 'sin_rehenes': 'Sin rehenes',
        'limite_turnos': 'Límite de turnos',
    }).plot(kind='bar', stacked=True, rot=0, ax=ax)
    ax.set(title='Resultados de las partidas', xlabel='', ylabel='Partidas')
    ax.legend(fontsize=10, loc='upper left', bbox_to_anchor=(1.01, 1))
    fig.tight_layout()
    fig.savefig(salida / '07_resultados.png', dpi=220)
    plt.close(fig)


def main():
    parser = argparse.ArgumentParser(description='comparacion de estrategias del banco')
    parser.add_argument('--partidas', type=int, default=200, help='partidas por estrategia')
    args = parser.parse_args()
    if args.partidas < 1:
        parser.error('el numero de partidas debe ser positivo')
    salida = BASE / ('resultados_experimentos' if args.partidas == 200 else f'resultados_{args.partidas}')
    salida.mkdir(exist_ok=True)
    # usamos las mismas semillas y un proceso para las dos estrategias
    resultados = batch_run(BancoExperimento, parameters={
        'ruta_plano': str(BASE / 'final.txt'), 'estrategia': ESTRATEGIAS,
    }, rng=list(range(args.partidas)), max_steps=MAX_TURNOS,
        number_processes=1, data_collection_period=-1, display_progress=True)
    datos = pd.DataFrame(resultados)
    # verificamos que cada semilla tenga exactamente una partida de cada estrategia
    assert len(datos) == 2 * args.partidas, 'cantidad inesperada de partidas'
    assert not datos.duplicated(['seed', 'estrategia']).any(), 'hay partidas duplicadas'
    assert set(datos['seed']) == set(range(args.partidas)), 'faltan semillas'
    assert set(datos['estrategia']) == set(ESTRATEGIAS), 'faltan estrategias'
    datos, resumen, causas, diferencias = resumir(datos)
    datos = datos.sort_values(['seed', 'estrategia'])
    datos[['seed', 'estrategia', 'RunId', 'Turnos', 'Rescatados', 'Perdidos', 'Dano',
           'Resultado', 'Terminado', 'Victoria', 'TiempoPasoMs']].to_csv(
        salida / 'partidas.csv', index=False, encoding='utf-8-sig')
    resumen.to_csv(salida / 'resumen.csv', encoding='utf-8-sig')
    causas.to_csv(salida / 'resultados_por_causa.csv', encoding='utf-8-sig')
    diferencias.to_csv(salida / 'diferencias_medias.csv', index=False, encoding='utf-8-sig')
    # guardamos las condiciones para que el experimento se pueda repetir
    (salida / 'configuracion.json').write_text(json.dumps({
        'partidas_por_estrategia': args.partidas, 'semillas': list(range(args.partidas)),
        'max_turnos': MAX_TURNOS, 'procesos': 1, 'python': platform.python_version(),
        'mesa': version('Mesa'), 'pandas': pd.__version__, 'sistema': platform.platform(),
        'tiempo': 'media por partida del tiempo de cada step original en milisegundos',
        'nota': 'las mismas semillas no garantizan la misma secuencia de eventos aleatorios',
    }, indent=2, ensure_ascii=False), encoding='utf-8')
    print('\nRESUMEN POR ESTRATEGIA\n', resumen.round(4).to_string())
    print('\nRESULTADOS POR CAUSA\n', causas.to_string())
    print('\nDIFERENCIAS DE MEDIAS\n', diferencias.round(4).to_string(index=False))
    graficar(datos, resumen, causas, salida)
    print('\nArchivos guardados en:', salida)


if __name__ == '__main__':
    main()
