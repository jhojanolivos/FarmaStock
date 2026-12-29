package com.farmastock.app.features.alertas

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

@Composable fun AlertsScreen(store:FarmaStore){
    val scope=rememberCoroutineScope()
    val low=store.alerts.optJSONArray("stock_bajo")?.objects().orEmpty()
    val expired=store.alerts.optJSONArray("vencidos")?.objects().orEmpty()
    val upcoming=store.alerts.optJSONArray("proximos")?.objects().orEmpty()
    Column(Modifier.fillMaxSize(),verticalArrangement=Arrangement.spacedBy(10.dp)){
        SectionTitle("Alertas","Control de existencias y vencimientos")
        Row(horizontalArrangement=Arrangement.spacedBy(8.dp)){
            listOf(7,15,30,60,90).forEach{days->FilterChip(selected=store.alertDays==days,onClick={store.run(scope){store.loadAlerts(days)}},label={Text("${days}d")},enabled=!store.busy)}
        }
        Text("Próximos vencimientos hasta ${store.alerts.str("hasta")}")
        LazyColumn(Modifier.weight(1f),verticalArrangement=Arrangement.spacedBy(8.dp)){
            item{Text("Stock bajo (${low.size})",fontWeight=FontWeight.Bold,color=Rojo)}
            if(low.isEmpty())item{Empty("Sin alertas de stock bajo.")}
            items(low){p->Panel{Text(p.str("nombre"),fontWeight=FontWeight.Bold);Text("Disponible: ${p.num("disponible")} · Mínimo: ${p.num("stock_minimo")}")}}
            item{Text("Lotes vencidos (${expired.size})",fontWeight=FontWeight.Bold,color=Rojo)}
            if(expired.isEmpty())item{Empty("Sin lotes vencidos.")}
            items(expired){p->Panel{Text(p.str("nombre"),fontWeight=FontWeight.Bold);Text("Lote ${p.str("numero_lote")} · ${p.num("cantidad")} uds.");Text("Venció: ${p.str("fecha_vencimiento").take(10)}",color=Rojo)}}
            item{Text("Próximos a vencer (${upcoming.size})",fontWeight=FontWeight.Bold,color=Verde)}
            if(upcoming.isEmpty())item{Empty("Sin próximos vencimientos.")}
            items(upcoming){p->Panel{Text(p.str("nombre"),fontWeight=FontWeight.Bold);Text("Lote ${p.str("numero_lote")} · ${p.num("cantidad")} uds.");Text("Vence: ${p.str("fecha_vencimiento").take(10)}")}}
        }
    }
}
