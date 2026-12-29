package com.farmastock.app.features.movimientos

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import com.farmastock.app.core.network.*
import com.farmastock.app.core.state.FarmaStore
import com.farmastock.app.core.ui.*

@Composable fun MovementsScreen(store:FarmaStore){
    val scope=rememberCoroutineScope()
    var kind by remember{mutableStateOf("Todos")}
    val meds=listOf(Option("","Todos los medicamentos"))+store.medicines.map{Option(it.num("id").toString(),"${it.str("nombre")} · ${it.str("concentracion")}")}
    val result=store.movements.filter{kind=="Todos"||it.str("tipo")==kind}
    Column(Modifier.fillMaxSize(),verticalArrangement=Arrangement.spacedBy(10.dp)){
        SectionTitle("Movimientos","Trazabilidad de entradas, salidas y bajas · fechas UTC")
        SelectField("Medicamento",store.historyFilter?.toString().orEmpty(),meds,!store.busy){id->store.run(scope){store.loadHistory(id.toIntOrNull())}}
        Row(horizontalArrangement=Arrangement.spacedBy(5.dp)){
            listOf("Todos","ENTRADA","SALIDA","BAJA").forEach{f->FilterChip(selected=kind==f,onClick={kind=f},label={Text(f.lowercase().replaceFirstChar{it.uppercase()})})}
        }
        if(result.isEmpty())Empty("No hay movimientos en la consulta.")
        LazyColumn(Modifier.weight(1f),verticalArrangement=Arrangement.spacedBy(9.dp)){
            items(result,key={it.num("id")}){p->Panel{
                Text("${p.str("tipo")} · ${p.num("cantidad")} unidades",fontWeight=FontWeight.Bold,color=if(p.str("tipo")=="ENTRADA")Verde else Rojo)
                Text(p.str("medicamento"))
                Text("Lote: ${p.str("numero_lote")}  ·  Saldo: ${p.num("saldo_lote")}")
                Text("Responsable: ${p.str("responsable")}")
                Text(p.str("fecha"))
                if(p.str("motivo").isNotBlank())Text("Motivo: ${p.str("motivo")}")
            }}
            if(store.moreMovements)item{OutlinedButton(onClick={store.run(scope){store.loadHistory(store.historyFilter,true)}},enabled=!store.busy,modifier=Modifier.fillMaxWidth()){Text("Cargar movimientos anteriores")}}
        }
    }
}
