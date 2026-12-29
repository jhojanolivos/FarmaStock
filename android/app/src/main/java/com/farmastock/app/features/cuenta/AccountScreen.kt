package com.farmastock.app.features.cuenta

import androidx.compose.foundation.layout.*
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import com.farmastock.app.core.network.*
import com.farmastock.app.core.state.FarmaStore
import com.farmastock.app.core.ui.*

@Composable fun AccountScreen(store:FarmaStore,onLogout:()->Unit){
    val scope=rememberCoroutineScope()
    var changing by remember{mutableStateOf(false)}
    val user=store.user
    Column(Modifier.fillMaxSize(),verticalArrangement=Arrangement.spacedBy(12.dp)){
        SectionTitle("Mi cuenta")
        if(user!=null)Panel {
            Text(user.str("nombre"),fontWeight=FontWeight.Bold)
            Text(user.str("correo"));Text("Rol: ${user.str("rol")}")
            Text(if(user.active())"Cuenta activa" else "Cuenta inactiva",color=Verde)
        }
        OutlinedButton(onClick={store.error="";changing=true},enabled=!store.busy,modifier=Modifier.fillMaxWidth()){Text("Cambiar contraseña")}
        Button(onClick={store.logout();onLogout()},enabled=!store.busy,modifier=Modifier.fillMaxWidth()){Text("Cerrar sesión")}
    }
    if(changing)FormDialog("Cambiar contraseña",listOf(Field("actual","Contraseña actual",secret=true),
        Field("nueva","Nueva contraseña (mín. 12 caracteres)",secret=true),Field("confirmar","Confirmar nueva",secret=true)),
        store,{changing=false;store.error=""}){v->
        if(v["nueva"]!=v["confirmar"])store.error="Las contraseñas no coinciden"
        else store.run(scope){store.password(v["actual"]!!,v["nueva"]!!);changing=false;onLogout()}
    }
}
