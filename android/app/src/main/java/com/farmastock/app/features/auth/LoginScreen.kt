package com.farmastock.app.features.auth

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.farmastock.app.core.state.FarmaStore
import com.farmastock.app.core.ui.*

@Composable fun LoginScreen(store:FarmaStore) {
    val scope=rememberCoroutineScope()
    var server by remember { mutableStateOf("http://10.0.2.2:3000/api") }
    var correo by remember { mutableStateOf("") }
    var password by remember { mutableStateOf("") }
    Column(Modifier.fillMaxSize().safeDrawingPadding().verticalScroll(rememberScrollState()).padding(24.dp),
        verticalArrangement=Arrangement.Center,horizontalAlignment=Alignment.CenterHorizontally) {
        Text("✚  FarmaStock",fontSize=32.sp,fontWeight=FontWeight.Bold,color=Verde)
        Text("Inventario de farmacia",color=Verde)
        Spacer(Modifier.height(28.dp))
        Panel {
            OutlinedTextField(correo,{correo=it},label={Text("Correo electrónico")},singleLine=true,modifier=Modifier.fillMaxWidth())
            OutlinedTextField(password,{password=it},label={Text("Contraseña")},singleLine=true,
                visualTransformation=PasswordVisualTransformation(),modifier=Modifier.fillMaxWidth())
            OutlinedTextField(server,{server=it},label={Text("Dirección de la API")},singleLine=true,modifier=Modifier.fillMaxWidth())
            Text("Emulador: 10.0.2.2. Para un celular físico, usa la IP del servidor.",fontSize=12.sp)
            if(store.error.isNotBlank()) Text(store.error,color=Rojo)
            if(store.notice.isNotBlank()) Text(store.notice,color=Verde)
            Button(onClick={store.run(scope){store.login(server,correo,password);password=""}},
                enabled=!store.busy&&correo.isNotBlank()&&password.isNotBlank(),modifier=Modifier.fillMaxWidth()) {
                Text(if(store.busy) "Conectando…" else "Iniciar sesión")
            }
        }
    }
}
