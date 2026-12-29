package com.farmastock.app

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.foundation.layout.*
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import com.farmastock.app.core.state.FarmaStore
import com.farmastock.app.core.ui.*
import com.farmastock.app.features.auth.LoginScreen
import com.farmastock.app.features.inventario.InventoryScreen
import com.farmastock.app.features.movimientos.MovementsScreen
import com.farmastock.app.features.alertas.AlertsScreen
import com.farmastock.app.features.catalogos.CatalogsScreen
import com.farmastock.app.features.usuarios.UsersScreen
import com.farmastock.app.features.cuenta.AccountScreen

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContent {
            MaterialTheme(colorScheme=lightColorScheme(primary=Verde,background=Fondo,surface=Color.White)) {
                FarmaStockApp()
            }
        }
    }
}
enum class Section(val title:String) {
    INVENTORY("Inventario"), MOVEMENTS("Movimientos"), ALERTS("Alertas"),
    CATALOGS("Catálogos"), USERS("Usuarios"), ACCOUNT("Mi cuenta")
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable fun FarmaStockApp() {
    val store=remember{FarmaStore()}
    val scope=rememberCoroutineScope()
    var section by remember { mutableStateOf(Section.INVENTORY) }
    if(store.user==null) {
        Surface(Modifier.fillMaxSize(),color=Fondo) { LoginScreen(store) }
    } else {
        val sections=Section.values().filter { it!=Section.USERS || store.admin }
        val selected=if(section in sections) section else Section.INVENTORY
        Scaffold(containerColor=Fondo,topBar={
            Column {
                TopAppBar(title={Text("✚ FarmaStock")},actions={
                    TextButton(onClick={store.run(scope){store.refresh()}},enabled=!store.busy) {
                        Text("Actualizar",color=Color.White)
                    }
                },colors=TopAppBarDefaults.topAppBarColors(containerColor=Verde,titleContentColor=Color.White))
                ScrollableTabRow(selectedTabIndex=sections.indexOf(selected),edgePadding=0.dp) {
                    sections.forEach { tab -> Tab(selected=tab==selected,onClick={section=tab},text={Text(tab.title)}) }
                }
                if (store.busy) LinearProgressIndicator(Modifier.fillMaxWidth())
                if (store.error.isNotBlank()) Row(Modifier.fillMaxWidth().padding(horizontal=12.dp)) {
                    Text(store.error,color=Rojo,modifier=Modifier.weight(1f))
                    TextButton(onClick={store.error=""}){Text("Cerrar")}
                }
                if (store.notice.isNotBlank()) Text(store.notice,color=Verde,modifier=Modifier.padding(horizontal=16.dp,vertical=3.dp))
            }
        }) { padding ->
            Box(Modifier.fillMaxSize().padding(padding).padding(14.dp)) {
                when(selected) {
                    Section.INVENTORY -> InventoryScreen(store){ id ->
                        section=Section.MOVEMENTS
                        store.run(scope){store.loadHistory(id)}
                    }
                    Section.MOVEMENTS -> MovementsScreen(store)
                    Section.ALERTS -> AlertsScreen(store)
                    Section.CATALOGS -> CatalogsScreen(store)
                    Section.USERS -> UsersScreen(store)
                    Section.ACCOUNT -> AccountScreen(store){section=Section.INVENTORY}
                }
            }
        }
    }
}
